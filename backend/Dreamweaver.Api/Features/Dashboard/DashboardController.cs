using System.Text.Json.Serialization;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Users;
using Dreamweaver.Api.Features.Worlds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Dashboard;

/// <summary>One of the caller's worlds, with activity numbers.</summary>
public sealed record DashboardWorldDto(
    Guid Id,
    string Name,
    WorldVisibility Visibility,
    string AccentColor,
    string? CoverImageUrl,
    int ArticleCount,
    int RelationshipCount,
    DateTimeOffset LastUpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

/// <summary>A recently edited article and the world it belongs to.</summary>
public sealed record RecentArticleDto(
    Guid Id,
    Guid WorldId,
    string WorldName,
    string Title,
    ArticleType Type,
    DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

public sealed record DashboardTotalsDto(int Worlds, int Articles, int Relationships);

/// <summary>
/// The signed-in member's dashboard. Built from several entities at once: the user, their worlds,
/// their articles and the relationship counts.
/// </summary>
public sealed record DashboardDto(
    UserDto User,
    IReadOnlyList<DashboardWorldDto> Worlds,
    IReadOnlyList<RecentArticleDto> RecentArticles,
    DashboardTotalsDto Totals,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

public interface IDashboardService
{
    Task<Result<DashboardDto>> GetAsync(CancellationToken cancellationToken);
}

public sealed class DashboardService(
    AppDbContext db,
    ICurrentUser currentUser,
    WorldLinks worldLinks,
    ArticleLinks articleLinks,
    LinkGenerator linkGenerator) : IDashboardService
{
    private const int RecentArticleCount = 5;

    public async Task<Result<DashboardDto>> GetAsync(CancellationToken cancellationToken)
    {
        if (currentUser.Id is not { } userId)
        {
            return Error.Unauthorized();
        }

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Error.Unauthorized();
        }

        var worlds = await db.Worlds
            .AsNoTracking()
            .Where(w => w.OwnerId == userId)
            .Select(w => new
            {
                w.Id,
                w.Name,
                w.Visibility,
                w.AccentColor,
                w.CoverImageUrl,
                w.UpdatedAt,
                ArticleCount = w.Articles.Count,
                RelationshipCount = w.Relationships.Count,
                LastArticleUpdate = w.Articles.Max(a => (DateTimeOffset?)a.UpdatedAt),
            })
            .ToListAsync(cancellationToken);

        var recentArticles = await db.Articles
            .AsNoTracking()
            .Where(a => a.World.OwnerId == userId)
            .OrderByDescending(a => a.UpdatedAt)
            .Take(RecentArticleCount)
            .Select(a => new { a.Id, a.WorldId, WorldName = a.World.Name, a.Title, a.Type, a.UpdatedAt })
            .ToListAsync(cancellationToken);

        var worldDtos = worlds
            .Select(w => new DashboardWorldDto(
                w.Id,
                w.Name,
                w.Visibility,
                w.AccentColor,
                w.CoverImageUrl,
                w.ArticleCount,
                w.RelationshipCount,
                w.LastArticleUpdate is { } articleUpdate && articleUpdate > w.UpdatedAt ? articleUpdate : w.UpdatedAt,
                worldLinks.ForWorld(w.Id, canEdit: true)))
            .OrderByDescending(w => w.LastUpdatedAt)
            .ToList();

        var recentDtos = recentArticles
            .Select(a => new RecentArticleDto(
                a.Id, a.WorldId, a.WorldName, a.Title, a.Type, a.UpdatedAt,
                articleLinks.ForArticle(a.WorldId, a.Id, canEdit: true)))
            .ToList();

        var totals = new DashboardTotalsDto(
            worlds.Count,
            worlds.Sum(w => w.ArticleCount),
            worlds.Sum(w => w.RelationshipCount));

        var links = new LinksBuilder()
            .Add("self", linkGenerator.GetPathByRouteValues(DashboardController.GetRoute, null))
            .Add("myWorlds", linkGenerator.GetPathByRouteValues(WorldLinks.ListRoute, new { scope = "mine" }))
            .Add("createWorld", linkGenerator.GetPathByRouteValues(WorldLinks.ListRoute, null), "POST")
            .Build();

        return new DashboardDto(UserDto.From(user), worldDtos, recentDtos, totals, links);
    }
}

/// <summary>The signed-in member's dashboard.</summary>
[ApiController]
[Route("api/me/dashboard")]
[Tags("Dashboard")]
public sealed class DashboardController(IDashboardService dashboard) : ControllerBase
{
    public const string GetRoute = "GetDashboard";

    /// <summary>Get my dashboard</summary>
    /// <remarks>
    /// Aggregated resource built from several entities: the user, their worlds (with article and
    /// relationship counts), the 5 most recently edited articles across those worlds, and totals.
    /// </remarks>
    /// <response code="200">The dashboard.</response>
    /// <response code="401">Not signed in.</response>
    [HttpGet(Name = GetRoute)]
    [Authorize]
    [ProducesResponseType<DashboardDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        this.ToActionResult(await dashboard.GetAsync(cancellationToken), Ok);
}
