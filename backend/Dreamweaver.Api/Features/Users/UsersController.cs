using Dreamweaver.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Users;

/// <summary>User management. Admins only.</summary>
[ApiController]
[Route("api/users")]
[Tags("Users")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class UsersController(IUserService users) : ControllerBase
{
    /// <summary>List users</summary>
    /// <param name="query">Search and paging.</param>
    /// <response code="200">A page of users.</response>
    /// <response code="400">A query value has the wrong type.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Not an admin.</response>
    /// <response code="422">A query value is out of range.</response>
    [HttpGet(Name = UserLinks.ListRoute)]
    [ProducesResponseType<PagedResponse<UserSummaryDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> List([FromQuery] UserListQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await users.ListAsync(query, cancellationToken), Ok);

    /// <summary>Change a user's role</summary>
    /// <remarks>Signs the user out of all sessions so their next token has the new role. Admins can't demote themselves.</remarks>
    /// <param name="userId">User id.</param>
    /// <param name="request">The new role.</param>
    /// <response code="200">The updated user.</response>
    /// <response code="400">The body is missing or isn't valid JSON.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Not an admin.</response>
    /// <response code="404">No such user.</response>
    /// <response code="422">Invalid role, or an admin demoting themselves.</response>
    [HttpPut("{userId:guid}/role", Name = UserLinks.RoleRoute)]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> ChangeRole(Guid userId, ChangeRoleRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await users.ChangeRoleAsync(userId, request, cancellationToken), Ok);

    /// <summary>Delete a user</summary>
    /// <remarks>Deletes the account, all of its worlds (with their articles and relationships) and its sessions. Admins can't delete themselves.</remarks>
    /// <param name="userId">User id.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Not an admin.</response>
    /// <response code="404">No such user.</response>
    /// <response code="422">An admin deleting themselves.</response>
    [HttpDelete("{userId:guid}", Name = UserLinks.DeleteRoute)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Delete(Guid userId, CancellationToken cancellationToken) =>
        this.ToActionResult(await users.DeleteAsync(userId, cancellationToken), NoContent);
}
