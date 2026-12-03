using System.Globalization;
using System.Text;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Users;
using Microsoft.AspNetCore.Identity;

namespace Dreamweaver.Api.Features.Auth;

public interface ITwoFactorService
{
    Task<Result<TwoFactorStatusDto>> GetStatusAsync(CancellationToken cancellationToken);

    Task<Result<TwoFactorSetupDto>> SetupAsync(CancellationToken cancellationToken);

    Task<Result<RecoveryCodesDto>> EnableAsync(TwoFactorCodeRequest request, CancellationToken cancellationToken);

    Task<Result> DisableAsync(TwoFactorCodeRequest request, CancellationToken cancellationToken);

    Task<Result<AuthSession>> VerifyLoginAsync(TwoFactorVerifyRequest request, ClientInfo client, CancellationToken cancellationToken);
}

/// <summary>
/// TOTP two-factor authentication with Identity's built-in authenticator provider (works with Google
/// Authenticator, Microsoft Authenticator, 1Password, …). The secret key is stored in the user_tokens table.
/// </summary>
public sealed class TwoFactorService(
    UserManager<AppUser> userManager,
    ICurrentUser currentUser,
    IAuthService auth,
    TokenService tokens,
    AccessTokenDenylist denylist) : ITwoFactorService
{
    private const string Issuer = "Dreamweaver";
    private const int RecoveryCodeCount = 10;
    private const string ExpiredChallenge = "This sign-in attempt has expired. Sign in again.";

    private static string Provider => TokenOptions.DefaultAuthenticatorProvider;

    public async Task<Result<TwoFactorStatusDto>> GetStatusAsync(CancellationToken cancellationToken)
    {
        if (await CurrentUserAsync() is not { } user)
        {
            return Error.Unauthorized();
        }

        return new TwoFactorStatusDto(user.TwoFactorEnabled, await userManager.CountRecoveryCodesAsync(user));
    }

    public async Task<Result<TwoFactorSetupDto>> SetupAsync(CancellationToken cancellationToken)
    {
        if (await CurrentUserAsync() is not { } user)
        {
            return Error.Unauthorized();
        }

        if (user.TwoFactorEnabled)
        {
            return Error.Conflict("code", "Two-factor authentication is already on. Turn it off first to use a new key.");
        }

        await userManager.ResetAuthenticatorKeyAsync(user);
        var key = await userManager.GetAuthenticatorKeyAsync(user) ?? "";

        var label = Uri.EscapeDataString($"{Issuer}:{user.Email}");
        var uri = $"otpauth://totp/{label}?secret={key}&issuer={Uri.EscapeDataString(Issuer)}&digits=6";
        return new TwoFactorSetupDto(FormatKey(key), uri);
    }

    public async Task<Result<RecoveryCodesDto>> EnableAsync(TwoFactorCodeRequest request, CancellationToken cancellationToken)
    {
        if (await CurrentUserAsync() is not { } user)
        {
            return Error.Unauthorized();
        }

        if (user.TwoFactorEnabled)
        {
            return Error.Conflict("code", "Two-factor authentication is already on.");
        }

        if (string.IsNullOrEmpty(await userManager.GetAuthenticatorKeyAsync(user)))
        {
            return Error.Validation("code", "Set up the authenticator app first.");
        }

        if (!await userManager.VerifyTwoFactorTokenAsync(user, Provider, NormalizeCode(request.Code)))
        {
            return Error.Validation("code", "That code isn't valid. Check that the time on your phone is correct and try again.");
        }

        await userManager.SetTwoFactorEnabledAsync(user, true);
        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount) ?? [];
        return new RecoveryCodesDto(codes.ToList());
    }

    public async Task<Result> DisableAsync(TwoFactorCodeRequest request, CancellationToken cancellationToken)
    {
        if (await CurrentUserAsync() is not { } user)
        {
            return Error.Unauthorized();
        }

        if (!user.TwoFactorEnabled)
        {
            return Error.Conflict("code", "Two-factor authentication is already off.");
        }

        if (!await IsValidCodeAsync(user, request.Code, recoveryCode: null)
            && !await IsValidCodeAsync(user, code: null, recoveryCode: request.Code))
        {
            return Error.Validation("code", "That code isn't valid.");
        }

        await userManager.SetTwoFactorEnabledAsync(user, false);
        await userManager.ResetAuthenticatorKeyAsync(user);
        await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 0);
        return Result.Success;
    }

    public async Task<Result<AuthSession>> VerifyLoginAsync(TwoFactorVerifyRequest request, ClientInfo client, CancellationToken cancellationToken)
    {
        var challenge = await tokens.ValidateTwoFactorChallengeAsync(request.ChallengeToken);
        if (challenge is null || await denylist.IsRevokedAsync(challenge.Jti, cancellationToken))
        {
            return Error.Unauthorized(ExpiredChallenge);
        }

        var user = await userManager.FindByIdAsync(challenge.UserId.ToString());
        if (user is null || !user.TwoFactorEnabled)
        {
            return Error.Unauthorized(ExpiredChallenge);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return Error.Unauthorized("Too many failed attempts. Try again in a few minutes.");
        }

        if (!await IsValidCodeAsync(user, request.Code, request.RecoveryCode))
        {
            // Wrong codes count towards the same lockout as wrong passwords.
            await auth.RecordFailedAttemptAsync(user, cancellationToken);
            return Error.Unauthorized("That code isn't valid.");
        }

        // Single use: the challenge can't complete a second login.
        if (!await denylist.TryRevokeAsync(challenge.Jti, challenge.ExpiresAt, cancellationToken))
        {
            return Error.Unauthorized(ExpiredChallenge);
        }

        await auth.ResetFailedAttemptsAsync(user, cancellationToken);
        return await auth.StartSessionAsync(user, client, cancellationToken);
    }

    private async Task<bool> IsValidCodeAsync(AppUser user, string? code, string? recoveryCode)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            return await userManager.VerifyTwoFactorTokenAsync(user, Provider, NormalizeCode(code));
        }

        return !string.IsNullOrWhiteSpace(recoveryCode)
            && (await userManager.RedeemTwoFactorRecoveryCodeAsync(user, recoveryCode)).Succeeded;
    }

    private async Task<AppUser?> CurrentUserAsync() =>
        currentUser.Id is { } id ? await userManager.FindByIdAsync(id.ToString()) : null;

    /// <summary>"123 456" and "123-456" are both fine.</summary>
    private static string NormalizeCode(string code) =>
        code.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);

    /// <summary>"ABCDEFGHIJKL" becomes "abcd efgh ijkl", easier to type into an app.</summary>
    private static string FormatKey(string key)
    {
        var result = new StringBuilder();
        for (var i = 0; i < key.Length; i += 4)
        {
            result.Append(key.AsSpan(i, Math.Min(4, key.Length - i))).Append(' ');
        }

        return result.ToString().TrimEnd().ToLower(CultureInfo.InvariantCulture);
    }
}
