using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Auth;

public interface IAuthService
{
    Task<Result<AuthSession>> RegisterAsync(RegisterRequest request, ClientInfo client, CancellationToken cancellationToken);

    Task<Result<LoginOutcome>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken cancellationToken);

    Task<Result<AuthSession>> RefreshAsync(string? refreshToken, ClientInfo client, CancellationToken cancellationToken);

    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken);

    Task<Result> LogoutEverywhereAsync(CancellationToken cancellationToken);

    Task<Result<UserDto>> GetCurrentUserAsync(CancellationToken cancellationToken);

    /// <summary>Starts a new session (a new refresh token family). Also used after the 2FA step.</summary>
    Task<AuthSession> StartSessionAsync(AppUser user, ClientInfo client, CancellationToken cancellationToken);

    Task RecordFailedAttemptAsync(AppUser user, CancellationToken cancellationToken);

    Task ResetFailedAttemptsAsync(AppUser user, CancellationToken cancellationToken);
}

/// <summary>
/// Sign-up, sign-in and the refresh token strategy: rotation with reuse detection.
/// Every refresh revokes the presented token and issues a new one in the same family.
/// Presenting a token that was already revoked means it was copied, so the whole family is revoked.
/// </summary>
public sealed partial class AuthService(
    AppDbContext db,
    UserManager<AppUser> userManager,
    TokenService tokens,
    AccessTokenDenylist denylist,
    ICurrentUser currentUser,
    TimeProvider clock,
    ILogger<AuthService> logger) : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";
    private const string InvalidRefreshToken = "Your session has expired. Sign in again.";

    public async Task<Result<AuthSession>> RegisterAsync(RegisterRequest request, ClientInfo client, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return Error.Conflict("email", "An account with this email already exists.");
        }

        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            Role = UserRole.Member,
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            // Two registrations racing for the same email end up here.
            if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return Error.Conflict("email", "An account with this email already exists.");
            }

            return Error.Validation("password", string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        return await StartSessionAsync(user, client, cancellationToken);
    }

    public async Task<Result<LoginOutcome>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Error.Unauthorized(InvalidCredentials);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return Error.Unauthorized("Too many failed attempts. Try again in a few minutes.");
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            // Counts towards the lockout (5 failures lock the account for 5 minutes).
            await RecordFailedAttemptAsync(user, cancellationToken);
            return Error.Unauthorized(InvalidCredentials);
        }

        await ResetFailedAttemptsAsync(user, cancellationToken);

        if (await userManager.GetTwoFactorEnabledAsync(user))
        {
            return new LoginOutcome(null, tokens.CreateTwoFactorChallenge(user));
        }

        return new LoginOutcome(await StartSessionAsync(user, client, cancellationToken), null);
    }

    public async Task<Result<AuthSession>> RefreshAsync(string? refreshToken, ClientInfo client, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Error.Unauthorized(InvalidRefreshToken);
        }

        var hash = TokenService.HashRefreshToken(refreshToken);
        var stored = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null)
        {
            return Error.Unauthorized(InvalidRefreshToken);
        }

        var now = clock.GetUtcNow();
        if (stored.RevokedAt is not null)
        {
            // Reuse detection: this token was already rotated or revoked, so someone has a copy of it.
            LogReuseDetected(logger, stored.UserId, stored.FamilyId);
            await RevokeFamilyAsync(stored.FamilyId, now, cancellationToken);
            return Error.Unauthorized(InvalidRefreshToken);
        }

        if (stored.ExpiresAt <= now)
        {
            return Error.Unauthorized(InvalidRefreshToken);
        }

        var user = await userManager.FindByIdAsync(stored.UserId.ToString());
        if (user is null)
        {
            return Error.Unauthorized(InvalidRefreshToken);
        }

        var next = tokens.CreateRefreshToken();
        var nextId = Guid.CreateVersion7();

        // Revoke the old token atomically. If another request rotated it first, treat this one as reuse.
        var rotated = await db.RefreshTokens
            .Where(t => t.Id == stored.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.ReplacedByTokenId, nextId),
                cancellationToken);

        if (rotated == 0)
        {
            LogReuseDetected(logger, stored.UserId, stored.FamilyId);
            await RevokeFamilyAsync(stored.FamilyId, now, cancellationToken);
            return Error.Unauthorized(InvalidRefreshToken);
        }

        return await IssueAsync(user, stored.FamilyId, nextId, next, client, cancellationToken);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();

        if (!string.IsNullOrEmpty(refreshToken))
        {
            var hash = TokenService.HashRefreshToken(refreshToken);
            await db.RefreshTokens
                .Where(t => t.TokenHash == hash && t.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);
        }

        await RevokeCurrentAccessTokenAsync(cancellationToken);
    }

    public async Task<Result> LogoutEverywhereAsync(CancellationToken cancellationToken)
    {
        if (currentUser.Id is not { } userId)
        {
            return Error.Unauthorized();
        }

        await RevokeAllRefreshTokensAsync(db, userId, clock.GetUtcNow(), cancellationToken);
        await RevokeCurrentAccessTokenAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<Result<UserDto>> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        if (currentUser.Id is not { } userId)
        {
            return Error.Unauthorized();
        }

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null ? Error.Unauthorized("This account no longer exists.") : UserDto.From(user);
    }

    /// <summary>Also used by the 2FA step, where a wrong code counts as a failed attempt too.</summary>
    public Task RecordFailedAttemptAsync(AppUser user, CancellationToken cancellationToken) =>
        WithConcurrencyRetryAsync(user, () => userManager.AccessFailedAsync(user), cancellationToken);

    public Task ResetFailedAttemptsAsync(AppUser user, CancellationToken cancellationToken) =>
        WithConcurrencyRetryAsync(user, () => userManager.ResetAccessFailedCountAsync(user), cancellationToken);

    public Task<AuthSession> StartSessionAsync(AppUser user, ClientInfo client, CancellationToken cancellationToken) =>
        IssueAsync(user, familyId: Guid.CreateVersion7(), Guid.CreateVersion7(), tokens.CreateRefreshToken(), client, cancellationToken);

    /// <summary>Used when a user is deleted, their role changes, or they log out everywhere.</summary>
    public static Task<int> RevokeAllRefreshTokensAsync(AppDbContext db, Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);

    private async Task<AuthSession> IssueAsync(
        AppUser user, Guid familyId, Guid refreshTokenId, IssuedRefreshToken refreshToken, ClientInfo client, CancellationToken cancellationToken)
    {
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = refreshTokenId,
            UserId = user.Id,
            TokenHash = refreshToken.Hash,
            FamilyId = familyId,
            ExpiresAt = refreshToken.ExpiresAt,
            CreatedAt = clock.GetUtcNow(),
            UserAgent = client.UserAgent,
            IpAddress = client.IpAddress,
        });
        await db.SaveChangesAsync(cancellationToken);

        var access = tokens.CreateAccessToken(user);
        return new AuthSession(new AuthResponse(access.Token, access.ExpiresInSeconds, UserDto.From(user)), refreshToken);
    }

    /// <summary>
    /// Identity updates the user row with an optimistic concurrency check. Two logins for the same account at
    /// the same moment would otherwise fail with a 500, so reload the user and try again.
    /// </summary>
    private async Task WithConcurrencyRetryAsync(AppUser user, Func<Task<IdentityResult>> update, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await update();
                return;
            }
            catch (DbUpdateConcurrencyException) when (attempt < 5)
            {
                await db.Entry(user).ReloadAsync(cancellationToken);
            }
        }
    }

    private Task<int> RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), cancellationToken);

    private async Task RevokeCurrentAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (currentUser.AccessTokenId is { } jti && currentUser.AccessTokenExpiresAt is { } expiresAt)
        {
            await denylist.TryRevokeAsync(jti, expiresAt, cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refresh token reuse detected for user {UserId}; revoking token family {FamilyId}")]
    private static partial void LogReuseDetected(ILogger logger, Guid userId, Guid familyId);
}
