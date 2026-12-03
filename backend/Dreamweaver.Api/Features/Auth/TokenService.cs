using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Dreamweaver.Api.Features.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>An issued access token and the details the API needs about it.</summary>
public sealed record IssuedAccessToken(string Token, string Jti, DateTimeOffset ExpiresAt, int ExpiresInSeconds);

/// <summary>A new refresh token: the raw value goes to the client, only the hash is stored.</summary>
public sealed record IssuedRefreshToken(string Token, string Hash, DateTimeOffset ExpiresAt);

/// <summary>A verified 2FA challenge token.</summary>
public sealed record TwoFactorChallenge(Guid UserId, string Jti, DateTimeOffset ExpiresAt);

/// <summary>
/// Creates and validates every token the API uses. This is the only place where JWTs are signed.
/// Access tokens and 2FA challenge tokens use the same key but different audiences, so one can't be used as the other.
/// </summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock)
{
    public const string Algorithm = SecurityAlgorithms.HmacSha256;
    public const string RoleClaim = "role";
    public const string NameClaim = "name";
    public const string PurposeClaim = "purpose";
    public const string TwoFactorPurpose = "2fa";

    private readonly JsonWebTokenHandler handler = new();

    private JwtOptions Jwt => options.Value;

    private SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Jwt.Secret));

    private string TwoFactorAudience => Jwt.Audience + "/2fa";

    public IssuedAccessToken CreateAccessToken(AppUser user)
    {
        var now = clock.GetUtcNow();
        var expiresAt = now.AddMinutes(Jwt.AccessTokenMinutes);
        var jti = Guid.NewGuid().ToString("N");

        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Jwt.Issuer,
            Audience = Jwt.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey, Algorithm),
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Email] = user.Email ?? "",
                [NameClaim] = user.DisplayName,
                [RoleClaim] = user.Role.ToString(),
                [JwtRegisteredClaimNames.Jti] = jti,
            },
        });

        return new IssuedAccessToken(token, jti, expiresAt, (int)(expiresAt - now).TotalSeconds);
    }

    /// <summary>Rules for accepting an access token. Used by the JwtBearer handler.</summary>
    public TokenValidationParameters AccessTokenValidation() => ValidationFor(Jwt.Audience);

    /// <summary>Short-lived token that proves the password step of a 2FA login succeeded.</summary>
    public string CreateTwoFactorChallenge(AppUser user)
    {
        var now = clock.GetUtcNow();
        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Jwt.Issuer,
            Audience = TwoFactorAudience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.AddMinutes(Jwt.TwoFactorChallengeMinutes).UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey, Algorithm),
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N"),
                [PurposeClaim] = TwoFactorPurpose,
            },
        });
    }

    public async Task<TwoFactorChallenge?> ValidateTwoFactorChallengeAsync(string token)
    {
        var result = await handler.ValidateTokenAsync(token, ValidationFor(TwoFactorAudience));
        if (!result.IsValid
            || result.ClaimsIdentity.FindFirst(PurposeClaim)?.Value != TwoFactorPurpose
            || !Guid.TryParse(result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Jti)?.Value is not { } jti
            || result.SecurityToken is not JsonWebToken jwt)
        {
            return null;
        }

        return new TwoFactorChallenge(userId, jti, new DateTimeOffset(jwt.ValidTo, TimeSpan.Zero));
    }

    /// <summary>64 random bytes, base64url-encoded. Only its hash is ever stored.</summary>
    public IssuedRefreshToken CreateRefreshToken()
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        return new IssuedRefreshToken(token, HashRefreshToken(token), clock.GetUtcNow().AddDays(Jwt.RefreshTokenDays));
    }

    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private TokenValidationParameters ValidationFor(string audience) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = SigningKey,
        RequireSignedTokens = true,

        // Only HS256. Tokens with "alg": "none" or any other algorithm are rejected.
        ValidAlgorithms = [Algorithm],
        ClockSkew = TimeSpan.FromSeconds(30),
        RoleClaimType = RoleClaim,
        NameClaimType = NameClaim,
    };
}

public static class ClaimsPrincipalExtensions
{
    public static string? Claim(this ClaimsPrincipal principal, string type) => principal.FindFirst(type)?.Value;
}
