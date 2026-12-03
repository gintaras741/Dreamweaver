using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Dreamweaver.Api.Common;

namespace Dreamweaver.Api.Features.Users;

/// <summary>A user account.</summary>
public sealed record UserDto(Guid Id, string Email, string DisplayName, UserRole Role, DateTimeOffset CreatedAt)
{
    public static UserDto From(AppUser user) =>
        new(user.Id, user.Email ?? "", user.DisplayName, user.Role, user.CreatedAt);
}

/// <summary>Compact user reference, e.g. a world's owner.</summary>
public sealed record UserRefDto(Guid Id, string DisplayName);

/// <summary>A user in the admin list.</summary>
public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string DisplayName,
    UserRole Role,
    DateTimeOffset CreatedAt,
    int WorldCount,
    bool TwoFactorEnabled,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

/// <summary>Query string of GET /api/users.</summary>
public sealed record UserListQuery : IPagedQuery
{
    /// <summary>Matches email or display name.</summary>
    public string? Search { get; init; }

    /// <summary>1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Items per page, 1–100.</summary>
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>Body of PUT /api/users/{userId}/role.</summary>
public sealed record ChangeRoleRequest
{
    /// <example>Admin</example>
    [Required]
    public UserRole? Role { get; init; }
}
