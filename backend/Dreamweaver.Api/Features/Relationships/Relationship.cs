using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Features.Relationships;

/// <summary>A directed, typed edge from a source article to a target article in the same world.</summary>
public sealed class Relationship : IAuditable
{
    public const int DescriptionMaxLength = 500;

    public Guid Id { get; set; }

    /// <summary>Copied from the source article so the whole world graph can be read with one indexed query.</summary>
    public Guid WorldId { get; set; }

    public World World { get; set; } = null!;

    public Guid SourceArticleId { get; set; }

    public Article SourceArticle { get; set; } = null!;

    public Guid TargetArticleId { get; set; }

    public Article TargetArticle { get; set; } = null!;

    public RelationshipType Type { get; set; }

    public string? Description { get; set; }

    public int? StartYear { get; set; }

    public int? EndYear { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
