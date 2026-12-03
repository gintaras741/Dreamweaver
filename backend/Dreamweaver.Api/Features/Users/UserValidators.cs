using Dreamweaver.Api.Common;
using FluentValidation;

namespace Dreamweaver.Api.Features.Users;

public sealed class UserListQueryValidator : AbstractValidator<UserListQuery>
{
    public UserListQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(100).SafeText();
        this.AddPagingRules();
    }
}

public sealed class ChangeRoleRequestValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleRequestValidator() =>
        RuleFor(x => x.Role).NotNull().WithMessage("Role is required.").IsInEnum();
}
