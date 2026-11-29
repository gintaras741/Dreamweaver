namespace Dreamweaver.Api.Features.Users;

/// <summary>A user account.</summary>
public sealed record UserDto(Guid Id, string Email, string DisplayName, UserRole Role, DateTimeOffset CreatedAt)
{
    public static UserDto From(AppUser user) =>
        new(user.Id, user.Email ?? "", user.DisplayName, user.Role, user.CreatedAt);
}

/// <summary>Compact user reference, e.g. a world's owner.</summary>
public sealed record UserRefDto(Guid Id, string DisplayName);
