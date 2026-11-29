using Microsoft.AspNetCore.Identity;

namespace Dreamweaver.Api.Features.Users;

public enum UserRole
{
    Member,
    Admin,
}

/// <summary>
/// Application user. Identity provides email, password hash, lockout and 2FA fields;
/// we add a display name and a single role that goes into the JWT.
/// </summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public const int DisplayNameMinLength = 2;
    public const int DisplayNameMaxLength = 50;

    public string DisplayName { get; set; } = "";

    public UserRole Role { get; set; } = UserRole.Member;

    public DateTimeOffset CreatedAt { get; set; }
}
