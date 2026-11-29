using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Text.Json.Serialization;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Users;

namespace Dreamweaver.Api.Features.Worlds;

/// <summary>A world as shown in lists and on cards.</summary>
public sealed record WorldSummaryDto(
    Guid Id,
    string Name,
    string Summary,
    string? Genre,
    WorldVisibility Visibility,
    string AccentColor,
    string? CoverImageUrl,
    UserRefDto Owner,
    int ArticleCount,
    int RelationshipCount,
    DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

/// <summary>Full world details.</summary>
public sealed record WorldDto(
    Guid Id,
    string Name,
    string Summary,
    string? Description,
    string? Genre,
    WorldVisibility Visibility,
    string AccentColor,
    string? CoverImageUrl,
    UserRefDto Owner,
    int ArticleCount,
    int RelationshipCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

/// <summary>Body for creating or replacing a world.</summary>
public sealed record WorldRequest
{
    /// <summary>World name, 2–100 characters.</summary>
    /// <example>Valderia</example>
    [Required]
    public string Name { get; init; } = "";

    /// <summary>Short pitch shown on cards, up to 300 characters.</summary>
    /// <example>A river kingdom held together by an old crown and older grudges.</example>
    [Required]
    public string Summary { get; init; } = "";

    /// <summary>Longer description (plain text or markdown), up to 5000 characters.</summary>
    /// <example>Valderia sits where the Ash and the Vael rivers meet.</example>
    public string? Description { get; init; }

    /// <summary>Free-text genre, up to 50 characters.</summary>
    /// <example>high fantasy</example>
    public string? Genre { get; init; }

    /// <summary>Public worlds are visible to everyone. Defaults to Private.</summary>
    /// <example>Public</example>
    public WorldVisibility Visibility { get; init; } = WorldVisibility.Private;

    /// <summary>Hex colour used to tint the world's pages. Defaults to #7A2E2E.</summary>
    /// <example>#7A2E2E</example>
    public string? AccentColor { get; init; }

    /// <summary>http(s) URL or a site path starting with '/'.</summary>
    /// <example>/images/seed/valderia.jpg</example>
    public string? CoverImageUrl { get; init; }

    public void ApplyTo(World world)
    {
        world.Name = Name.Trim();
        world.Summary = Summary.Trim();
        world.Description = Text.TrimToNull(Description);
        world.Genre = Text.TrimToNull(Genre);
        world.Visibility = Visibility;
        world.AccentColor = Text.TrimToNull(AccentColor)?.ToUpperInvariant() ?? World.DefaultAccentColor;
        world.CoverImageUrl = Text.TrimToNull(CoverImageUrl);
    }
}

/// <summary>Query string of GET /api/worlds.</summary>
public sealed record WorldListQuery : IPagedQuery
{
    public static readonly string[] Scopes = ["public", "mine", "all"];
    public static readonly string[] Sorts = ["updated", "name"];

    /// <summary>public (default), mine (signed in) or all (admin only).</summary>
    public string? Scope { get; init; }

    /// <summary>Matches name or summary.</summary>
    public string? Search { get; init; }

    /// <summary>Exact genre, case-insensitive.</summary>
    public string? Genre { get; init; }

    /// <summary>updated (default, newest first) or name.</summary>
    public string? Sort { get; init; }

    /// <summary>1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Items per page, 1–100.</summary>
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

/// <summary>A world plus the numbers shown next to it, loaded in one query.</summary>
public sealed record WorldRow(World World, UserRefDto Owner, int ArticleCount, int RelationshipCount)
{
    public static readonly Expression<Func<World, WorldRow>> Projection = w => new WorldRow(
        w,
        new UserRefDto(w.Owner.Id, w.Owner.DisplayName),
        w.Articles.Count,
        w.Relationships.Count);

    public WorldSummaryDto ToSummary(IReadOnlyDictionary<string, Link> links) => new(
        World.Id, World.Name, World.Summary, World.Genre, World.Visibility, World.AccentColor, World.CoverImageUrl,
        Owner, ArticleCount, RelationshipCount, World.UpdatedAt, links);

    public WorldDto ToDto(IReadOnlyDictionary<string, Link> links) => new(
        World.Id, World.Name, World.Summary, World.Description, World.Genre, World.Visibility, World.AccentColor,
        World.CoverImageUrl, Owner, ArticleCount, RelationshipCount, World.CreatedAt, World.UpdatedAt, links);
}
