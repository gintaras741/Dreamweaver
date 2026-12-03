using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Users;

public interface IUserService
{
    Task<Result<PagedResponse<UserSummaryDto>>> ListAsync(UserListQuery query, CancellationToken cancellationToken);

    Task<Result<UserDto>> ChangeRoleAsync(Guid userId, ChangeRoleRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>
/// User management for admins. The controller already requires the Admin role; the checks here are a second line.
/// Changing a role or deleting a user revokes their refresh tokens. Their current access token keeps working
/// until it expires (at most 15 minutes), since access tokens are checked without a database lookup.
/// </summary>
public sealed class UserService(
    AppDbContext db,
    UserManager<AppUser> userManager,
    ICurrentUser currentUser,
    UserLinks links,
    TimeProvider clock) : IUserService
{
    public async Task<Result<PagedResponse<UserSummaryDto>>> ListAsync(UserListQuery query, CancellationToken cancellationToken)
    {
        if (RequireAdmin() is { } error)
        {
            return error;
        }

        var users = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = SearchPattern.Contains(query.Search);
            users = users.Where(u =>
                EF.Functions.ILike(u.Email!, pattern, SearchPattern.EscapeCharacter) ||
                EF.Functions.ILike(u.DisplayName, pattern, SearchPattern.EscapeCharacter));
        }

        var totalCount = await users.CountAsync(cancellationToken);
        var rows = await users
            .OrderBy(u => u.CreatedAt)
            .ThenBy(u => u.Id)
            .Skip(query.Skip())
            .Take(query.PageSize)
            .Select(u => new
            {
                User = u,
                WorldCount = db.Worlds.Count(w => w.OwnerId == u.Id),
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new UserSummaryDto(
                r.User.Id,
                r.User.Email ?? "",
                r.User.DisplayName,
                r.User.Role,
                r.User.CreatedAt,
                r.WorldCount,
                r.User.TwoFactorEnabled,
                links.ForUser(r.User.Id, isCurrentUser: r.User.Id == currentUser.Id)))
            .ToList();

        return new PagedResponse<UserSummaryDto>(items, query.Page, query.PageSize, totalCount, links.ForList(query, totalCount));
    }

    public async Task<Result<UserDto>> ChangeRoleAsync(Guid userId, ChangeRoleRequest request, CancellationToken cancellationToken)
    {
        if (RequireAdmin() is { } error)
        {
            return error;
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Error.NotFound("User not found.");
        }

        var role = request.Role ?? user.Role;
        if (user.Id == currentUser.Id && role != UserRole.Admin)
        {
            return Error.Validation("role", "You can't remove your own admin role.");
        }

        if (user.Role != role)
        {
            user.Role = role;
            await userManager.UpdateAsync(user);

            // The role is inside the access token, so force a fresh sign-in to pick up the new one.
            await AuthService.RevokeAllRefreshTokensAsync(db, user.Id, clock.GetUtcNow(), cancellationToken);
        }

        return UserDto.From(user);
    }

    public async Task<Result> DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (RequireAdmin() is { } error)
        {
            return error;
        }

        if (userId == currentUser.Id)
        {
            return Error.Validation("userId", "You can't delete your own account here.");
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Error.NotFound("User not found.");
        }

        // Worlds (and everything in them) and refresh tokens are removed by ON DELETE CASCADE.
        await userManager.DeleteAsync(user);
        return Result.Success;
    }

    private Error? RequireAdmin() =>
        !currentUser.IsAuthenticated ? Error.Unauthorized()
        : !currentUser.IsAdmin ? Error.Forbidden("Only admins can manage users.")
        : null;
}
