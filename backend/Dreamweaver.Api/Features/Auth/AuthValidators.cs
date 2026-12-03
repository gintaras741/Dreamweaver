using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Users;
using FluentValidation;

namespace Dreamweaver.Api.Features.Auth;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(256).EmailAddress().SafeText();
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Must(p => p.Any(char.IsLetter)).WithMessage("Password must contain at least one letter.")
            .Must(p => p.Any(char.IsDigit)).WithMessage("Password must contain at least one digit.")
            .SafeText();
        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .Must(n => n.Trim().Length >= AppUser.DisplayNameMinLength).WithMessage($"Must be at least {AppUser.DisplayNameMinLength} characters.")
            .MaximumLength(AppUser.DisplayNameMaxLength)
            .SafeText();
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(256).SafeText();
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128).SafeText();
    }
}
