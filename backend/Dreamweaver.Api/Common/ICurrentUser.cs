using Dreamweaver.Api.Features.Users;

namespace Dreamweaver.Api.Common;

/// <summary>Who is making the request. Services use this, never HttpContext directly.</summary>
public interface ICurrentUser
{
    /// <summary>The user id, or null for a guest.</summary>
    Guid? Id { get; }

    UserRole? Role { get; }

    bool IsAuthenticated { get; }

    bool IsAdmin { get; }

    /// <summary>The jti of the access token used for this request (needed to revoke it on logout).</summary>
    string? AccessTokenId { get; }

    DateTimeOffset? AccessTokenExpiresAt { get; }
}
