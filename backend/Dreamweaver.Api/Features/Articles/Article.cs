using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Features.Articles;

public enum ArticleType
{
    Character,
    Place,
    Event,
    Organisation,
    Item,
    Lore,
}

public sealed class Article : IAuditable
{
    public const int TitleMaxLength = 150;
    public const int SummaryMaxLength = 300;
    public const int MaxTags = 10;
    public const int TagMaxLength = 30;

    public Guid Id { get; set; }

    public Guid WorldId { get; set; }

    public World World { get; set; } = null!;

    public string Title { get; set; } = "";

    /// <summary>Upper-cased title, used for the case-insensitive "unique per world" rule.</summary>
    public string NormalizedTitle { get; set; } = "";

    public ArticleType Type { get; set; }

    public string? Summary { get; set; }

    /// <summary>Tiptap document JSON, stored as jsonb. Kept as JSON (not HTML) so it can be parsed later.</summary>
    public string Content { get; set; } = ArticleContent.EmptyDocument;

    /// <summary>In-world year: birth / founding / start. Meaning depends on <see cref="Type"/>.</summary>
    public int? StartYear { get; set; }

    /// <summary>In-world year: death / dissolution / end.</summary>
    public int? EndYear { get; set; }

    public List<string> Tags { get; set; } = [];

    public string? CoverImageUrl { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<Relationship> OutgoingRelationships { get; set; } = [];

    public List<Relationship> IncomingRelationships { get; set; } = [];

    public static string NormalizeTitle(string title) => title.Trim().ToUpperInvariant();
}
