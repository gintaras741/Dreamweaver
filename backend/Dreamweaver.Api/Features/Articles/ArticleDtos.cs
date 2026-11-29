using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dreamweaver.Api.Common;

namespace Dreamweaver.Api.Features.Articles;

/// <summary>An article in a list (without its content).</summary>
public sealed record ArticleSummaryDto(
    Guid Id,
    Guid WorldId,
    string Title,
    ArticleType Type,
    string? Summary,
    int? StartYear,
    int? EndYear,
    IReadOnlyList<string> Tags,
    string? CoverImageUrl,
    DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links)
{
    public static ArticleSummaryDto From(Article a, IReadOnlyDictionary<string, Link> links) =>
        new(a.Id, a.WorldId, a.Title, a.Type, a.Summary, a.StartYear, a.EndYear, a.Tags, a.CoverImageUrl, a.UpdatedAt, links);
}

/// <summary>A full article, including its Tiptap content.</summary>
public sealed record ArticleDto(
    Guid Id,
    Guid WorldId,
    string Title,
    ArticleType Type,
    string? Summary,
    JsonElement Content,
    int? StartYear,
    int? EndYear,
    IReadOnlyList<string> Tags,
    string? CoverImageUrl,
    int RelationshipCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links)
{
    public static ArticleDto From(Article a, int relationshipCount, IReadOnlyDictionary<string, Link> links) =>
        new(a.Id, a.WorldId, a.Title, a.Type, a.Summary, ArticleContent.Parse(a.Content), a.StartYear, a.EndYear,
            a.Tags, a.CoverImageUrl, relationshipCount, a.CreatedAt, a.UpdatedAt, links);
}

/// <summary>Body for creating or replacing an article.</summary>
public sealed record ArticleRequest
{
    /// <summary>Title, 1–150 characters, unique within the world (ignoring case).</summary>
    /// <example>King Juozas II</example>
    [Required]
    public string Title { get; init; } = "";

    /// <summary>Article type.</summary>
    /// <example>Character</example>
    [Required]
    public ArticleType? Type { get; init; }

    /// <summary>One or two sentences, up to 300 characters.</summary>
    /// <example>The last king of Valderia to ride into battle himself.</example>
    public string? Summary { get; init; }

    /// <summary>Tiptap document (an object with "type": "doc"), up to 200 KB. Defaults to an empty document.</summary>
    /// <example>{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"Juozas was crowned at twenty-five."}]}]}</example>
    public JsonElement? Content { get; init; }

    /// <summary>In-world start year (born / founded / began).</summary>
    /// <example>451</example>
    public int? StartYear { get; init; }

    /// <summary>In-world end year (died / dissolved / ended). Can't be before StartYear.</summary>
    /// <example>500</example>
    public int? EndYear { get; init; }

    /// <summary>Up to 10 tags, each up to 30 characters. Stored in lowercase.</summary>
    /// <example>["royalty", "house vardas"]</example>
    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>http(s) URL or a site path starting with '/'.</summary>
    /// <example>/images/seed/valderia-juozas-ii.jpg</example>
    public string? CoverImageUrl { get; init; }

    public static IReadOnlyList<string> NormalizeTags(IEnumerable<string>? tags) =>
        (tags ?? [])
            .OfType<string>()
            .Select(tag => tag.Trim().ToLowerInvariant())
            .Where(tag => tag.Length > 0)
            .Distinct()
            .ToList();

    public void ApplyTo(Article article)
    {
        article.Title = Title.Trim();
        article.NormalizedTitle = Article.NormalizeTitle(Title);
        article.Type = Type ?? ArticleType.Lore;
        article.Summary = Text.TrimToNull(Summary);
        article.Content = Content is { } content ? content.GetRawText() : ArticleContent.EmptyDocument;
        article.StartYear = StartYear;
        article.EndYear = EndYear;
        article.Tags = [.. NormalizeTags(Tags)];
        article.CoverImageUrl = Text.TrimToNull(CoverImageUrl);
    }
}

/// <summary>Query string of GET /api/worlds/{worldId}/articles.</summary>
public sealed record ArticleListQuery : IPagedQuery
{
    public static readonly string[] Sorts = ["title", "updated", "startYear"];

    /// <summary>Only articles of this type (Character, Place, Event, Organisation, Item, Lore).</summary>
    public string? Type { get; init; }

    /// <summary>Matches title, summary or tags.</summary>
    public string? Search { get; init; }

    /// <summary>Only articles with this exact tag.</summary>
    public string? Tag { get; init; }

    /// <summary>title (default), updated (newest first) or startYear (earliest first).</summary>
    public string? Sort { get; init; }

    /// <summary>1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Items per page, 1–100.</summary>
    public int PageSize { get; init; } = Paging.DefaultPageSize;

    public ArticleType? ParsedType => Enum.TryParse<ArticleType>(Type, ignoreCase: true, out var type) ? type : null;
}
