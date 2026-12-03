using System.ComponentModel.DataAnnotations;
using Dreamweaver.Api.Common;
using FluentValidation;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>Whether 2FA is on, and how many unused recovery codes are left.</summary>
public sealed record TwoFactorStatusDto(bool Enabled, int RecoveryCodesLeft);

/// <summary>A new authenticator key. Show <c>otpauthUri</c> as a QR code, or let the user type <c>sharedKey</c>.</summary>
public sealed record TwoFactorSetupDto(string SharedKey, string OtpauthUri);

/// <summary>One-time recovery codes. Shown only once.</summary>
public sealed record RecoveryCodesDto(IReadOnlyList<string> RecoveryCodes);

/// <summary>A code from the authenticator app (or, for disabling, a recovery code).</summary>
public sealed record TwoFactorCodeRequest
{
    /// <example>123456</example>
    [Required]
    public string Code { get; init; } = "";
}

/// <summary>Second login step. Send either <c>code</c> or <c>recoveryCode</c>.</summary>
public sealed record TwoFactorVerifyRequest
{
    /// <summary>The challenge token returned by POST /api/auth/login.</summary>
    [Required]
    public string ChallengeToken { get; init; } = "";

    /// <summary>6-digit code from the authenticator app.</summary>
    /// <example>123456</example>
    public string? Code { get; init; }

    /// <summary>One of the recovery codes, if the phone isn't available.</summary>
    public string? RecoveryCode { get; init; }
}

public sealed class TwoFactorCodeRequestValidator : AbstractValidator<TwoFactorCodeRequest>
{
    public TwoFactorCodeRequestValidator() =>
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32).SafeText();
}

public sealed class TwoFactorVerifyRequestValidator : AbstractValidator<TwoFactorVerifyRequest>
{
    public TwoFactorVerifyRequestValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty().MaximumLength(4096).SafeText();
        RuleFor(x => x.Code).MaximumLength(32).SafeText();
        RuleFor(x => x.RecoveryCode).MaximumLength(32).SafeText();
        RuleFor(x => x)
            .Must(x => string.IsNullOrWhiteSpace(x.Code) != string.IsNullOrWhiteSpace(x.RecoveryCode))
            .WithMessage("Send either a code or a recovery code.")
            .OverridePropertyName("code");
    }
}
