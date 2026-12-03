using System.ComponentModel.DataAnnotations;
using Dreamweaver.Api.Features.Users;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>Body of POST /api/auth/register.</summary>
public sealed record RegisterRequest
{
    /// <example>reader@example.com</example>
    [Required]
    public string Email { get; init; } = "";

    /// <summary>At least 8 characters with at least one letter and one digit.</summary>
    /// <example>correct horse 42</example>
    [Required]
    public string Password { get; init; } = "";

    /// <summary>Name shown to other users, 2–50 characters.</summary>
    /// <example>Rūta</example>
    [Required]
    public string DisplayName { get; init; } = "";
}

/// <summary>Body of POST /api/auth/login.</summary>
public sealed record LoginRequest
{
    /// <example>mira@dreamweaver.dev</example>
    [Required]
    public string Email { get; init; } = "";

    /// <example>Mira12345</example>
    [Required]
    public string Password { get; init; } = "";
}

/// <summary>A signed-in session. The refresh token is sent separately, as an HttpOnly cookie.</summary>
public sealed record AuthResponse(string AccessToken, int ExpiresIn, UserDto User);

/// <summary>
/// Result of the password step. Without 2FA this contains the tokens. With 2FA enabled it contains
/// only <c>requiresTwoFactor: true</c> and a challenge token for POST /api/auth/2fa/verify.
/// </summary>
public sealed record LoginResponse(bool RequiresTwoFactor, string? ChallengeToken, string? AccessToken, int? ExpiresIn, UserDto? User);

/// <summary>Where a request came from, stored with refresh tokens for auditing.</summary>
public sealed record ClientInfo(string? UserAgent, string? IpAddress);

/// <summary>A new session: what goes in the body plus the refresh token for the cookie.</summary>
public sealed record AuthSession(AuthResponse Response, IssuedRefreshToken RefreshToken);

/// <summary>Either a session, or (with 2FA) a challenge token.</summary>
public sealed record LoginOutcome(AuthSession? Session, string? ChallengeToken);
