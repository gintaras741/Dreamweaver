using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Dreamweaver.Api.Tests.Infrastructure.ApiFactory))]

namespace Dreamweaver.Api.Tests.Infrastructure;

public enum TestUser
{
    Guest,
    Mira,
    Tomas,
    Admin,
}

/// <summary>
/// Starts one PostgreSQL container for the whole test run, migrates and seeds it, and hosts the API in memory.
/// Tests read the seeded data but only change data they created themselves, so they can run in parallel.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // 64+ bytes, so tests can also forge HS512 tokens with the real key (to prove the algorithm is pinned).
    public const string JwtSecret = "test-secret-that-is-long-enough-for-hs256-and-hs512-0123456789-abcdefghij";
    public const string JwtIssuer = "dreamweaver";
    public const string JwtAudience = "dreamweaver";

    public static readonly IReadOnlyDictionary<TestUser, (string Email, string Password)> Accounts = new Dictionary<TestUser, (string, string)>
    {
        [TestUser.Mira] = ("mira@dreamweaver.dev", "Mira12345"),
        [TestUser.Tomas] = ("tomas@dreamweaver.dev", "Tomas12345"),
        [TestUser.Admin] = ("admin@dreamweaver.dev", "Admin12345"),
    };

    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("postgres:18").Build();
    private readonly Dictionary<TestUser, string> accessTokens = [];

    public async ValueTask InitializeAsync()
    {
        await database.StartAsync();

        // Building the host runs migrations and seeding. Then sign in once as each seeded user.
        var client = CreateAnonymousClient();
        foreach (var (user, (email, password)) in Accounts)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<LoginBody>();
            accessTokens[user] = body?.AccessToken ?? throw new InvalidOperationException("Login returned no token.");
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await database.DisposeAsync();
    }

    /// <summary>A client signed in as the given seeded user (or anonymous for Guest).</summary>
    public HttpClient CreateClient(TestUser user)
    {
        var client = CreateAnonymousClient();
        if (user != TestUser.Guest)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessTokens[user]);
        }

        return client;
    }

    /// <summary>
    /// HTTPS (so Secure cookies behave like in a browser) and no automatic cookie handling, so tests
    /// can send old refresh cookies on purpose.
    /// </summary>
    public HttpClient CreateAnonymousClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
        AllowAutoRedirect = false,
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", database.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Seed:Enabled", "true");
        builder.UseSetting("Seed:AdminPassword", Accounts[TestUser.Admin].Password);
        builder.UseSetting("Seed:MiraPassword", Accounts[TestUser.Mira].Password);
        builder.UseSetting("Seed:TomasPassword", Accounts[TestUser.Tomas].Password);
        builder.UseSetting("Jwt:Issuer", JwtIssuer);
        builder.UseSetting("Jwt:Audience", JwtAudience);
        builder.UseSetting("Jwt:Secret", JwtSecret);

        // High enough that the test suite itself never hits the login limit; RateLimitTests lowers it.
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100000");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
    }

    private sealed record LoginBody(string? AccessToken);
}
