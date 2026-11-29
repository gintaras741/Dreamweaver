using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Common;

/// <summary>
/// Every ownership / visibility decision goes through here. When worlds get collaborators
/// later, this is the one class that changes.
/// </summary>
public interface IWorldAuthorization
{
    /// <summary>Filters a query down to the worlds the caller may see.</summary>
    IQueryable<World> WhereReadable(IQueryable<World> worlds);

    bool CanRead(World world);

    bool CanEdit(World world);

    /// <summary>
    /// Null when the caller may edit the world's content. Otherwise 401 for guests,
    /// 404 when the world is private (so its existence doesn't leak) and 403 otherwise.
    /// </summary>
    Error? CheckCanEdit(World world);
}

public sealed class WorldAuthorization(ICurrentUser currentUser) : IWorldAuthorization
{
    public IQueryable<World> WhereReadable(IQueryable<World> worlds)
    {
        if (currentUser.IsAdmin)
        {
            return worlds;
        }

        var userId = currentUser.Id;
        return worlds.Where(w => w.Visibility == WorldVisibility.Public || w.OwnerId == userId);
    }

    public bool CanRead(World world) =>
        world.Visibility == WorldVisibility.Public || CanEdit(world);

    public bool CanEdit(World world) =>
        currentUser.IsAdmin || (currentUser.Id is { } userId && world.OwnerId == userId);

    public Error? CheckCanEdit(World world)
    {
        if (!currentUser.IsAuthenticated)
        {
            return Error.Unauthorized();
        }

        if (!CanRead(world))
        {
            return Error.NotFound("World not found.");
        }

        return CanEdit(world) ? null : Error.Forbidden("Only the owner of this world can change it.");
    }
}
