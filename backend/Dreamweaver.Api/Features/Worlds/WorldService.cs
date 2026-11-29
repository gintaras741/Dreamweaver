using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Worlds;

public interface IWorldService
{
    Task<Result<PagedResponse<WorldSummaryDto>>> ListAsync(WorldListQuery query, CancellationToken cancellationToken);

    Task<Result<WorldDto>> GetAsync(Guid worldId, CancellationToken cancellationToken);

    Task<Result<WorldDto>> CreateAsync(WorldRequest request, CancellationToken cancellationToken);

    Task<Result<WorldDto>> UpdateAsync(Guid worldId, WorldRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid worldId, CancellationToken cancellationToken);
}

public sealed class WorldService(
    AppDbContext db,
    ICurrentUser currentUser,
    IWorldAuthorization authorization,
    WorldLinks links) : IWorldService
{
    public async Task<Result<PagedResponse<WorldSummaryDto>>> ListAsync(WorldListQuery query, CancellationToken cancellationToken)
    {
        IQueryable<World> worlds = db.Worlds.AsNoTracking();

        switch (query.Scope?.ToUpperInvariant())
        {
            case null or "PUBLIC":
                worlds = worlds.Where(w => w.Visibility == WorldVisibility.Public);
                break;
            case "MINE":
                if (currentUser.Id is not { } userId)
                {
                    return Error.Unauthorized();
                }

                worlds = worlds.Where(w => w.OwnerId == userId);
                break;
            case "ALL":
                if (!currentUser.IsAuthenticated)
                {
                    return Error.Unauthorized();
                }

                if (!currentUser.IsAdmin)
                {
                    return Error.Forbidden("Only admins can list every world.");
                }

                break;
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = SearchPattern.Contains(query.Search);
            worlds = worlds.Where(w =>
                EF.Functions.ILike(w.Name, pattern, SearchPattern.EscapeCharacter) ||
                EF.Functions.ILike(w.Summary, pattern, SearchPattern.EscapeCharacter));
        }

        if (!string.IsNullOrWhiteSpace(query.Genre))
        {
            var genre = SearchPattern.Exact(query.Genre);
            worlds = worlds.Where(w => w.Genre != null && EF.Functions.ILike(w.Genre, genre, SearchPattern.EscapeCharacter));
        }

        var totalCount = await worlds.CountAsync(cancellationToken);

        var ordered = string.Equals(query.Sort, "name", StringComparison.OrdinalIgnoreCase)
            ? worlds.OrderBy(w => w.Name).ThenBy(w => w.Id)
            : worlds.OrderByDescending(w => w.UpdatedAt).ThenBy(w => w.Id);

        var rows = await ordered
            .Skip(query.Skip())
            .Take(query.PageSize)
            .Select(WorldRow.Projection)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => row.ToSummary(links.ForWorld(row.World.Id, authorization.CanEdit(row.World))))
            .ToList();

        return new PagedResponse<WorldSummaryDto>(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            links.ForList(query, totalCount, canCreate: currentUser.IsAuthenticated));
    }

    public async Task<Result<WorldDto>> GetAsync(Guid worldId, CancellationToken cancellationToken)
    {
        var row = await db.Worlds
            .AsNoTracking()
            .Where(w => w.Id == worldId)
            .Select(WorldRow.Projection)
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null || !authorization.CanRead(row.World))
        {
            return Error.NotFound("World not found.");
        }

        return row.ToDto(links.ForWorld(row.World.Id, authorization.CanEdit(row.World)));
    }

    public async Task<Result<WorldDto>> CreateAsync(WorldRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.Id is not { } userId)
        {
            return Error.Unauthorized();
        }

        var world = new World { Id = Guid.CreateVersion7(), OwnerId = userId };
        request.ApplyTo(world);

        db.Worlds.Add(world);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(world.Id, cancellationToken);
    }

    public async Task<Result<WorldDto>> UpdateAsync(Guid worldId, WorldRequest request, CancellationToken cancellationToken)
    {
        var world = await db.Worlds.SingleOrDefaultAsync(w => w.Id == worldId, cancellationToken);
        if (world is null)
        {
            return Error.NotFound("World not found.");
        }

        if (authorization.CheckCanEdit(world) is { } error)
        {
            return error;
        }

        request.ApplyTo(world);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(world.Id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(Guid worldId, CancellationToken cancellationToken)
    {
        var world = await db.Worlds.SingleOrDefaultAsync(w => w.Id == worldId, cancellationToken);
        if (world is null)
        {
            return Error.NotFound("World not found.");
        }

        if (authorization.CheckCanEdit(world) is { } error)
        {
            return error;
        }

        // Articles and relationships are removed by ON DELETE CASCADE in the database.
        db.Worlds.Remove(world);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }
}
