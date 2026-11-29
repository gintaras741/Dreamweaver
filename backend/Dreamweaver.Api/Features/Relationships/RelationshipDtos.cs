using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Text.Json.Serialization;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Articles;

namespace Dreamweaver.Api.Features.Relationships;

public enum RelationshipDirection
{
    /// <summary>The article in the URL is the source.</summary>
    Outgoing,

    /// <summary>The article in the URL is the target.</summary>
    Incoming,
}

/// <summary>Compact article reference used inside relationships and the graph.</summary>
public sealed record ArticleRefDto(Guid Id, string Title, ArticleType Type);

/// <summary>A relationship as seen from one of its two articles.</summary>
public sealed record RelationshipDto(
    Guid Id,
    Guid WorldId,
    string Type,
    string? Description,
    int? StartYear,
    int? EndYear,
    ArticleRefDto Source,
    ArticleRefDto Target,
    RelationshipDirection Direction,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

/// <summary>Body for creating or replacing a relationship. The source is always the article in the URL.</summary>
public sealed record RelationshipRequest
{
    /// <summary>The other article. Must be in the same world and not the source itself.</summary>
    /// <example>c0000000-0000-0000-0000-000000000002</example>
    [Required]
    public Guid? TargetArticleId { get; init; }

    /// <summary>Relationship type, 2–64 characters. Stored in lowercase, e.g. "born_in" becomes "born in".</summary>
    /// <example>ruled</example>
    [Required]
    public string Type { get; init; } = "";

    /// <summary>Optional note, up to 500 characters.</summary>
    /// <example>Crowned after his father's death at the Long Table.</example>
    public string? Description { get; init; }

    /// <summary>In-world year the relationship started.</summary>
    /// <example>476</example>
    public int? StartYear { get; init; }

    /// <summary>In-world year it ended. Can't be before StartYear.</summary>
    /// <example>499</example>
    public int? EndYear { get; init; }

    public void ApplyTo(Relationship relationship)
    {
        relationship.TargetArticleId = TargetArticleId ?? Guid.Empty;
        relationship.Type = RelationshipType.Create(Type);
        relationship.Description = Text.TrimToNull(Description);
        relationship.StartYear = StartYear;
        relationship.EndYear = EndYear;
    }
}

/// <summary>Query string of GET .../relationships.</summary>
public sealed record RelationshipListQuery : IPagedQuery
{
    public static readonly string[] Directions = ["both", "outgoing", "incoming"];

    /// <summary>both (default), outgoing or incoming, relative to the article in the URL.</summary>
    public string? Direction { get; init; }

    /// <summary>1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Items per page, 1–100.</summary>
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>A relationship plus both of its articles, loaded in one query.</summary>
public sealed record RelationshipRow(Relationship Relationship, ArticleRefDto Source, ArticleRefDto Target)
{
    public static readonly Expression<Func<Relationship, RelationshipRow>> Projection = r => new RelationshipRow(
        r,
        new ArticleRefDto(r.SourceArticle.Id, r.SourceArticle.Title, r.SourceArticle.Type),
        new ArticleRefDto(r.TargetArticle.Id, r.TargetArticle.Title, r.TargetArticle.Type));

    public RelationshipDto ToDto(Guid viewedFromArticleId, IReadOnlyDictionary<string, Link> links)
    {
        var r = Relationship;
        var direction = r.SourceArticleId == viewedFromArticleId ? RelationshipDirection.Outgoing : RelationshipDirection.Incoming;
        return new RelationshipDto(
            r.Id, r.WorldId, r.Type.Value, r.Description, r.StartYear, r.EndYear, Source, Target, direction, r.CreatedAt, r.UpdatedAt, links);
    }
}
