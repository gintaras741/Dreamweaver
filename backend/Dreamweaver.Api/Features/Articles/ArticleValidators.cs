using Dreamweaver.Api.Common;
using FluentValidation;

namespace Dreamweaver.Api.Features.Articles;

public sealed class ArticleRequestValidator : AbstractValidator<ArticleRequest>
{
    public ArticleRequestValidator()
    {
        RuleFor(x => x.Title)
            .Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage("Title is required.")
            .MaximumLength(Article.TitleMaxLength)
            .SafeText();
        RuleFor(x => x.Type).NotNull().WithMessage("Type is required.").IsInEnum();
        RuleFor(x => x.Summary).MaximumLength(Article.SummaryMaxLength).SafeText();
        RuleFor(x => x.EndYear).NotBefore(x => x.StartYear);
        RuleFor(x => x.CoverImageUrl).ImageUrl();

        RuleFor(x => x.Tags)
            .Must(tags => tags is null || ArticleRequest.NormalizeTags(tags).Count <= Article.MaxTags)
            .WithMessage($"At most {Article.MaxTags} tags.");
        RuleForEach(x => x.Tags)
            .NotNull()
            .Must(tag => tag.Trim().Length <= Article.TagMaxLength).WithMessage($"Each tag can be at most {Article.TagMaxLength} characters.")
            .SafeText();

        When(x => x.Content is not null, () =>
        {
            RuleFor(x => x.Content!.Value)
                .Must(ArticleContent.IsTiptapDocument).WithMessage("Content must be a Tiptap document: an object with \"type\": \"doc\".")
                .Must(ArticleContent.IsWithinSizeLimit).WithMessage("Content can be at most 200 KB.")
                .Must(ArticleContent.HasOnlyStorableText).WithMessage("Content contains characters that can't be stored.")
                .OverridePropertyName("content");
        });
    }
}

public sealed class ArticleListQueryValidator : AbstractValidator<ArticleListQuery>
{
    public ArticleListQueryValidator()
    {
        RuleFor(x => x.Type).OneOf(Enum.GetNames<ArticleType>());
        RuleFor(x => x.Sort).OneOf(ArticleListQuery.Sorts);
        RuleFor(x => x.Search).MaximumLength(100).SafeText();
        RuleFor(x => x.Tag).MaximumLength(Article.TagMaxLength).SafeText();
        this.AddPagingRules();
    }
}
