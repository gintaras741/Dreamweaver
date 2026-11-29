using Dreamweaver.Api.Common;
using FluentValidation;

namespace Dreamweaver.Api.Features.Relationships;

public sealed class RelationshipRequestValidator : AbstractValidator<RelationshipRequest>
{
    public RelationshipRequestValidator()
    {
        RuleFor(x => x.TargetArticleId)
            .NotNull().WithMessage("Target article is required.")
            .NotEqual(Guid.Empty).WithMessage("Target article is required.");
        RuleFor(x => x.Type)
            .Must(RelationshipType.IsValid)
            .WithMessage($"Type must be {RelationshipType.MinLength}–{RelationshipType.MaxLength} characters.")
            .SafeText();
        RuleFor(x => x.Description).MaximumLength(Relationship.DescriptionMaxLength).SafeText();
        RuleFor(x => x.EndYear).NotBefore(x => x.StartYear);
    }
}

public sealed class RelationshipListQueryValidator : AbstractValidator<RelationshipListQuery>
{
    public RelationshipListQueryValidator()
    {
        RuleFor(x => x.Direction).OneOf(RelationshipListQuery.Directions);
        this.AddPagingRules();
    }
}
