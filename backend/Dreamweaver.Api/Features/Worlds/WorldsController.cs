using Dreamweaver.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Worlds;

/// <summary>Worlds: the top of the World → Article → Relationship hierarchy.</summary>
[ApiController]
[Route("api/worlds")]
[Tags("Worlds")]
public sealed class WorldsController(IWorldService worlds) : ControllerBase
{
    /// <summary>List worlds</summary>
    /// <remarks>
    /// Paginated. `scope=public` (default) lists public worlds, `scope=mine` the caller's own worlds
    /// (requires sign-in) and `scope=all` every world (admins only).
    /// </remarks>
    /// <param name="query">Filters, sorting and paging.</param>
    /// <response code="200">A page of worlds.</response>
    /// <response code="400">A query value has the wrong type, e.g. `page=abc`.</response>
    /// <response code="401">`scope=mine` or `scope=all` without signing in.</response>
    /// <response code="403">`scope=all` as a non-admin.</response>
    /// <response code="422">A query value is out of range or not one of the allowed values.</response>
    [HttpGet(Name = WorldLinks.ListRoute)]
    [ProducesResponseType<PagedResponse<WorldSummaryDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> List([FromQuery] WorldListQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await worlds.ListAsync(query, cancellationToken), Ok);

    /// <summary>Get a world</summary>
    /// <remarks>World details with article / relationship counts and the owner.</remarks>
    /// <param name="worldId">World id.</param>
    /// <response code="200">The world.</response>
    /// <response code="404">The world doesn't exist, or it is private and the caller may not see it.</response>
    [HttpGet("{worldId:guid}", Name = WorldLinks.GetRoute)]
    [ProducesResponseType<WorldDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(Guid worldId, CancellationToken cancellationToken) =>
        this.ToActionResult(await worlds.GetAsync(worldId, cancellationToken), Ok);

    /// <summary>Create a world</summary>
    /// <remarks>The caller becomes the owner.</remarks>
    /// <param name="request">The new world.</param>
    /// <response code="201">Created. The `Location` header points at the new world.</response>
    /// <response code="400">The body is missing or isn't valid JSON of the right shape.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="422">One or more fields are invalid.</response>
    [Authorize]
    [HttpPost]
    [ProducesResponseType<WorldDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Create(WorldRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(
            await worlds.CreateAsync(request, cancellationToken),
            world => CreatedAtRoute(WorldLinks.GetRoute, new { worldId = world.Id }, world));

    /// <summary>Update a world</summary>
    /// <remarks>Replaces every editable field. Only the owner or an admin may do this.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="request">The new values.</param>
    /// <response code="200">The updated world.</response>
    /// <response code="400">The body is missing or isn't valid JSON of the right shape.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner.</response>
    /// <response code="404">The world doesn't exist or isn't visible to the caller.</response>
    /// <response code="422">One or more fields are invalid.</response>
    [Authorize]
    [HttpPut("{worldId:guid}")]
    [ProducesResponseType<WorldDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Update(Guid worldId, WorldRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await worlds.UpdateAsync(worldId, request, cancellationToken), Ok);

    /// <summary>Delete a world</summary>
    /// <remarks>Also deletes every article and relationship in it.</remarks>
    /// <param name="worldId">World id.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner.</response>
    /// <response code="404">The world doesn't exist or isn't visible to the caller.</response>
    [Authorize]
    [HttpDelete("{worldId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Delete(Guid worldId, CancellationToken cancellationToken) =>
        this.ToActionResult(await worlds.DeleteAsync(worldId, cancellationToken), NoContent);
}
