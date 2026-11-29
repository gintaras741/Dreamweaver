using Dreamweaver.Api.Common;
using FluentValidation;

namespace Dreamweaver.Api.Features.Worlds;

public sealed class WorldRequestValidator : AbstractValidator<WorldRequest>
{
    public WorldRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .Must(name => name.Trim().Length >= World.NameMinLength).WithMessage($"Must be at least {World.NameMinLength} characters.")
            .MaximumLength(World.NameMaxLength)
            .SafeText();
        RuleFor(x => x.Summary).NotNull().MaximumLength(World.SummaryMaxLength).SafeText();
        RuleFor(x => x.Description).MaximumLength(World.DescriptionMaxLength).SafeText();
        RuleFor(x => x.Genre).MaximumLength(World.GenreMaxLength).SafeText();
        RuleFor(x => x.Visibility).IsInEnum();
        RuleFor(x => x.AccentColor).HexColor();
        RuleFor(x => x.CoverImageUrl).ImageUrl();
    }
}

public sealed class WorldListQueryValidator : AbstractValidator<WorldListQuery>
{
    public WorldListQueryValidator()
    {
        RuleFor(x => x.Scope).OneOf(WorldListQuery.Scopes);
        RuleFor(x => x.Sort).OneOf(WorldListQuery.Sorts);
        RuleFor(x => x.Search).MaximumLength(100).SafeText();
        RuleFor(x => x.Genre).MaximumLength(World.GenreMaxLength).SafeText();
        this.AddPagingRules();
    }
}
