using System.Text;

namespace Dreamweaver.Api.Features.Auth;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "";

    public string Audience { get; set; } = "";

    /// <summary>HS256 signing key. At least 32 bytes, from the environment (Jwt__Secret).</summary>
    public string Secret { get; set; } = "";

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 14;

    public int TwoFactorChallengeMinutes { get; set; } = 5;

    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(Issuer)
        && !string.IsNullOrWhiteSpace(Audience)
        && Encoding.UTF8.GetByteCount(Secret) >= 32;
}

public sealed class AuthRateLimitOptions
{
    public const string Section = "RateLimiting";
    public const string Policy = "auth";

    /// <summary>Login / register / 2FA attempts per IP per minute.</summary>
    public int AuthPermitLimit { get; set; } = 10;
}
