using System.Globalization;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Auth;
using Dreamweaver.Api.Features.Dashboard;
using Dreamweaver.Api.Features.Graph;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Users;
using Dreamweaver.Api.Features.Worlds;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture));

// Database. The connection string is read lazily so tests can override it.
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("Default"))
    .UseSnakeCaseNamingConvention());
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.Section));
builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.Section));
builder.Services.AddScoped<DatabaseSeeder>();

// Identity: user store and password hashing only. Tokens are issued by our own service, not cookies.
builder.Services
    .AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddTokenProvider<AuthenticatorTokenProvider<AppUser>>(TokenOptions.DefaultAuthenticatorProvider);

// Same EF store, but 2FA recovery codes are stored as hashes.
builder.Services.AddScoped<IUserStore<AppUser>, RecoveryCodeHashingUserStore>();

// Authentication: JWT access tokens in the Authorization header, issued by TokenService.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.Section))
    .Validate(jwt => jwt.IsValid(), "Jwt:Issuer, Jwt:Audience and Jwt:Secret (at least 32 bytes) must be set.")
    .ValidateOnStart();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<AccessTokenDenylist>();
builder.Services.AddHostedService<TokenCleanupService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<TokenService>((options, tokens) =>
    {
        // Keep claim names as they are in the token ("sub", "role") instead of mapping them to long URIs.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = tokens.AccessTokenValidation();
        options.Events = new JwtBearerEvents { OnTokenValidated = AccessTokenEvents.RejectRevokedTokensAsync };
    });
builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<IWorldAuthorization, WorldAuthorization>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITwoFactorService, TwoFactorService>();

// Login / register rate limit per IP (429).
builder.Services.Configure<AuthRateLimitOptions>(builder.Configuration.GetSection(AuthRateLimitOptions.Section));
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(AuthRateLimitOptions.Policy, context =>
    {
        var limit = context.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<AuthRateLimitOptions>>().Value.AuthPermitLimit;
        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    });
    options.OnRejected = AccessTokenEvents.WriteTooManyRequestsAsync;
});

// Features
builder.Services.AddScoped<WorldAccess>();
builder.Services.AddScoped<WorldLinks>();
builder.Services.AddScoped<ArticleLinks>();
builder.Services.AddScoped<RelationshipLinks>();
builder.Services.AddScoped<IWorldService, WorldService>();
builder.Services.AddScoped<IArticleService, ArticleService>();
builder.Services.AddScoped<IRelationshipService, RelationshipService>();
builder.Services.AddScoped<IGraphService, GraphService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<UserLinks>();
builder.Services.AddScoped<IUserService, UserService>();

// Validation: everything goes through FluentValidation (422). Field names match the JSON (camelCase).
ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;
ValidatorOptions.Global.PropertyNameResolver = (_, member, _) =>
    member is null ? null : System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(member.Name);
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services
    .AddControllers(options =>
    {
        // No implicit [Required] for non-nullable properties: missing fields are a 422 from the validators, not a 400.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        // DataAnnotations don't validate anything here. [Required] on request DTOs only marks fields as required in OpenAPI.
        options.ModelValidatorProviders.Clear();
        options.Filters.Add<FluentValidationFilter>();
    })
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ModelBindingErrors.BadRequest);

// Used by the OpenAPI generator when it builds schemas.
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

// Errors: RFC 9457 ProblemDetails for everything, including 404s for unknown routes.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Behind the host's nginx in production: take the client IP and scheme (https) from the last
// X-Forwarded-* entry, the one nginx adds. The API port is bound to 127.0.0.1 only, so nothing but
// that proxy can reach it, and its headers are trusted. The login rate limit needs the real IP.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
builder.Services.AddOpenApi(options => options
    .AddDocumentTransformer<DocumentInfoTransformer>()
    .AddDocumentTransformer<BearerSecurityTransformer>()
    .AddOperationTransformer<BearerSecurityTransformer>());

var app = builder.Build();

// `dotnet run -- --seed` migrates and seeds an empty database, then exits (used by `make reset-db`).
if (args.Contains("--seed"))
{
    await DatabaseInitializer.InitializeAsync(app.Services, forceSeed: true, CancellationToken.None);
    return;
}

await DatabaseInitializer.InitializeAsync(app.Services, forceSeed: false, CancellationToken.None);

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi("/api/openapi/{documentName}.json");
app.MapScalarApiReference("/api/docs", options => options
    .WithTitle("Dreamweaver API")
    .WithOpenApiRoutePattern("/api/openapi/{documentName}.json")
    .AddPreferredSecuritySchemes(BearerSecurityTransformer.SchemeName));
app.MapHealthChecks("/api/health");
app.MapControllers();

await app.RunAsync();

static void ConfigureJson(System.Text.Json.JsonSerializerOptions json)
{
    // Enums are strings in both directions; numbers like "type": 3 are rejected.
    json.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

    // "startYear": "500" is a type error (400), not a number.
    json.NumberHandling = JsonNumberHandling.Strict;
}

// for WebApplicationFactory in tests
public partial class Program;
