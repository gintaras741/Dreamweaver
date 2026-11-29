using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Data.Seed;

internal sealed record SeedArticle(
    string Key,
    string Title,
    ArticleType Type,
    string Summary,
    int? StartYear,
    int? EndYear,
    IReadOnlyList<string> Tags,
    string Content,
    bool HasCover = false,
    Guid? Id = null);

internal sealed record SeedRelationship(
    string Source,
    string Type,
    string Target,
    int? StartYear = null,
    int? EndYear = null,
    string? Description = null);

internal sealed record SeedWorld(
    Guid Id,
    string Slug,
    Guid OwnerId,
    string Name,
    string Summary,
    string Description,
    string Genre,
    WorldVisibility Visibility,
    string AccentColor,
    IReadOnlyList<SeedArticle> Articles,
    IReadOnlyList<SeedRelationship> Relationships);
