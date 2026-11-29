using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Graph;

/// <summary>A graph node: one article.</summary>
public sealed record GraphNodeDto(Guid Id, string Title, ArticleType Type);

/// <summary>A graph edge: one relationship, from source to target.</summary>
public sealed record GraphEdgeDto(Guid Id, Guid Source, Guid Target, string Type);

/// <summary>Every article and relationship of a world.</summary>
public sealed record GraphDto(IReadOnlyList<GraphNodeDto> Nodes, IReadOnlyList<GraphEdgeDto> Edges);

public interface IGraphService
{
    Task<Result<GraphDto>> GetAsync(Guid worldId, CancellationToken cancellationToken);
}

public sealed class GraphService(AppDbContext db, WorldAccess worldAccess) : IGraphService
{
    public async Task<Result<GraphDto>> GetAsync(Guid worldId, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindReadableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var nodes = await db.Articles
            .AsNoTracking()
            .Where(a => a.WorldId == worldId)
            .OrderBy(a => a.Title)
            .Select(a => new GraphNodeDto(a.Id, a.Title, a.Type))
            .ToListAsync(cancellationToken);

        var edges = await db.Relationships
            .AsNoTracking()
            .Where(r => r.WorldId == worldId)
            .OrderBy(r => r.Id)
            .Select(r => new { r.Id, r.SourceArticleId, r.TargetArticleId, r.Type })
            .ToListAsync(cancellationToken);

        return new GraphDto(
            nodes,
            edges.Select(e => new GraphEdgeDto(e.Id, e.SourceArticleId, e.TargetArticleId, e.Type.Value)).ToList());
    }
}

/// <summary>The relationship graph of a world, for the graph view.</summary>
[ApiController]
[Route("api/worlds/{worldId:guid}/graph")]
[Tags("Graph")]
public sealed class GraphController(IGraphService graph) : ControllerBase
{
    public const string GetRoute = "GetWorldGraph";

    /// <summary>Get the relationship graph of a world</summary>
    /// <remarks>All articles as nodes and all relationships as edges. Same visibility rules as the world.</remarks>
    /// <param name="worldId">World id.</param>
    /// <response code="200">The graph.</response>
    /// <response code="404">The world doesn't exist or isn't visible to the caller.</response>
    [HttpGet(Name = GetRoute)]
    [ProducesResponseType<GraphDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(Guid worldId, CancellationToken cancellationToken) =>
        this.ToActionResult(await graph.GetAsync(worldId, cancellationToken), Ok);
}
