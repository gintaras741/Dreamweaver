using Dreamweaver.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Relationships;

/// <summary>Typed relationships between articles. A relationship belongs to its source article.</summary>
[ApiController]
[Route("api/worlds/{worldId:guid}/articles/{articleId:guid}/relationships")]
[Tags("Relationships")]
public sealed class RelationshipsController(IRelationshipService relationships) : ControllerBase
{
    /// <summary>List the relationships of an article</summary>
    /// <remarks>
    /// Paginated. Each item has compact `source` and `target` articles and a `direction` relative to the
    /// article in the URL.
    /// </remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Article id.</param>
    /// <param name="query">Direction filter and paging.</param>
    /// <response code="200">A page of relationships.</response>
    /// <response code="400">A query value has the wrong type, e.g. `page=abc`.</response>
    /// <response code="404">The world or article doesn't exist or isn't visible to the caller.</response>
    /// <response code="422">A query value is out of range or not one of the allowed values.</response>
    [HttpGet(Name = RelationshipLinks.ListRoute)]
    [ProducesResponseType<PagedResponse<RelationshipDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> List(Guid worldId, Guid articleId, [FromQuery] RelationshipListQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await relationships.ListAsync(worldId, articleId, query, cancellationToken), Ok);

    /// <summary>Get a relationship</summary>
    /// <remarks>The relationship must involve the article in the URL, as source or target.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Article id.</param>
    /// <param name="relationshipId">Relationship id.</param>
    /// <response code="200">The relationship.</response>
    /// <response code="404">It doesn't exist, isn't visible, or doesn't involve this article.</response>
    [HttpGet("{relationshipId:guid}", Name = RelationshipLinks.GetRoute)]
    [ProducesResponseType<RelationshipDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken) =>
        this.ToActionResult(await relationships.GetAsync(worldId, articleId, relationshipId, cancellationToken), Ok);

    /// <summary>Create a relationship</summary>
    /// <remarks>The article in the URL becomes the source.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Source article id.</param>
    /// <param name="request">Target, type and optional details.</param>
    /// <response code="201">Created. The `Location` header points at the new relationship.</response>
    /// <response code="400">The body is missing or isn't valid JSON of the right shape.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner of the world.</response>
    /// <response code="404">The world or source article doesn't exist or isn't visible to the caller.</response>
    /// <response code="409">The same source, target and type already exist.</response>
    /// <response code="422">Invalid fields, the target is the source itself, or the target is in another world.</response>
    [Authorize]
    [HttpPost]
    [ProducesResponseType<RelationshipDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Create(Guid worldId, Guid articleId, RelationshipRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(
            await relationships.CreateAsync(worldId, articleId, request, cancellationToken),
            relationship => CreatedAtRoute(RelationshipLinks.GetRoute, new { worldId, articleId, relationshipId = relationship.Id }, relationship));

    /// <summary>Update a relationship</summary>
    /// <remarks>Replaces every editable field. The source can't change; the target can. Use the source article's URL.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Source article id.</param>
    /// <param name="relationshipId">Relationship id.</param>
    /// <param name="request">The new values.</param>
    /// <response code="200">The updated relationship.</response>
    /// <response code="400">The body is missing or isn't valid JSON of the right shape.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner of the world.</response>
    /// <response code="404">It doesn't exist, isn't visible, or this article isn't its source.</response>
    /// <response code="409">The same source, target and type already exist.</response>
    /// <response code="422">Invalid fields, the target is the source itself, or the target is in another world.</response>
    [Authorize]
    [HttpPut("{relationshipId:guid}")]
    [ProducesResponseType<RelationshipDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Update(Guid worldId, Guid articleId, Guid relationshipId, RelationshipRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await relationships.UpdateAsync(worldId, articleId, relationshipId, request, cancellationToken), Ok);

    /// <summary>Delete a relationship</summary>
    /// <remarks>Use the source article's URL.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Source article id.</param>
    /// <param name="relationshipId">Relationship id.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner of the world.</response>
    /// <response code="404">It doesn't exist, isn't visible, or this article isn't its source.</response>
    [Authorize]
    [HttpDelete("{relationshipId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Delete(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken) =>
        this.ToActionResult(await relationships.DeleteAsync(worldId, articleId, relationshipId, cancellationToken), NoContent);
}
