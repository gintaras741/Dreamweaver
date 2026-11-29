using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Worlds;

/// <summary>Loads the parent world of a nested resource and applies the read / edit rules.</summary>
public sealed class WorldAccess(AppDbContext db, IWorldAuthorization authorization)
{
    public async Task<Result<World>> FindReadableAsync(Guid worldId, CancellationToken cancellationToken)
    {
        var world = await db.Worlds.AsNoTracking().SingleOrDefaultAsync(w => w.Id == worldId, cancellationToken);
        if (world is null || !authorization.CanRead(world))
        {
            return Error.NotFound("World not found.");
        }

        return world;
    }

    public async Task<Result<World>> FindEditableAsync(Guid worldId, CancellationToken cancellationToken)
    {
        var world = await db.Worlds.AsNoTracking().SingleOrDefaultAsync(w => w.Id == worldId, cancellationToken);
        if (world is null)
        {
            return Error.NotFound("World not found.");
        }

        return authorization.CheckCanEdit(world) is { } error ? error : world;
    }

    public bool CanEdit(World world) => authorization.CanEdit(world);
}
