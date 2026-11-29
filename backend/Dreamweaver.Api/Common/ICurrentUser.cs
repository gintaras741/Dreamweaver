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
}
