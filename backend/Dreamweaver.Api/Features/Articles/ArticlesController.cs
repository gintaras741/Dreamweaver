using Dreamweaver.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Dreamweaver.Api.Common.ApiContentTypes;

namespace Dreamweaver.Api.Features.Articles;

/// <summary>Articles inside a world.</summary>
[ApiController]
[Route("api/worlds/{worldId:guid}/articles")]
[Tags("Articles")]
public sealed class ArticlesController(IArticleService articles) : ControllerBase
{
    /// <summary>List the articles of a world</summary>
    /// <remarks>Paginated. List items leave out `content`; fetch a single article to get it.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="query">Filters, sorting and paging.</param>
    /// <response code="200">A page of articles.</response>
    /// <response code="400">A query value has the wrong type, e.g. `page=abc`.</response>
    /// <response code="404">The world doesn't exist or isn't visible to the caller.</response>
    /// <response code="422">A query value is out of range or not one of the allowed values.</response>
    [HttpGet(Name = ArticleLinks.ListRoute)]
    [ProducesResponseType<PagedResponse<ArticleSummaryDto>>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> List(Guid worldId, [FromQuery] ArticleListQuery query, CancellationToken cancellationToken) =>
        this.ToActionResult(await articles.ListAsync(worldId, query, cancellationToken), Ok);

    /// <summary>Get an article</summary>
    /// <remarks>The full article, including its Tiptap `content`.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Article id. Must belong to the world in the URL.</param>
    /// <response code="200">The article.</response>
    /// <response code="404">The world or article doesn't exist, isn't visible, or the article belongs to another world.</response>
    [HttpGet("{articleId:guid}", Name = ArticleLinks.GetRoute)]
    [ProducesResponseType<ArticleDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Get(Guid worldId, Guid articleId, CancellationToken cancellationToken) =>
        this.ToActionResult(await articles.GetAsync(worldId, articleId, cancellationToken), Ok);

    /// <summary>Create an article</summary>
    /// <param name="worldId">World id.</param>
    /// <param name="request">The new article.</param>
    /// <response code="201">Created. The `Location` header points at the new article.</response>
    /// <response code="400">The body is missing or isn't valid JSON of the right shape.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner of the world.</response>
    /// <response code="404">The world doesn't exist or isn't visible to the caller.</response>
    /// <response code="409">Another article in this world already has this title.</response>
    /// <response code="422">One or more fields are invalid.</response>
    [Authorize]
    [HttpPost]
    [ProducesResponseType<ArticleDto>(StatusCodes.Status201Created, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Create(Guid worldId, ArticleRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(
            await articles.CreateAsync(worldId, request, cancellationToken),
            article => CreatedAtRoute(ArticleLinks.GetRoute, new { worldId, articleId = article.Id }, article));

    /// <summary>Update an article</summary>
    /// <remarks>Replaces every editable field.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Article id.</param>
    /// <param name="request">The new values.</param>
    /// <response code="200">The updated article.</response>
    /// <response code="400">The body is missing or isn't valid JSON of the right shape.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner of the world.</response>
    /// <response code="404">The world or article doesn't exist or isn't visible to the caller.</response>
    /// <response code="409">Another article in this world already has this title.</response>
    /// <response code="422">One or more fields are invalid.</response>
    [Authorize]
    [HttpPut("{articleId:guid}")]
    [ProducesResponseType<ArticleDto>(StatusCodes.Status200OK, Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<IActionResult> Update(Guid worldId, Guid articleId, ArticleRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await articles.UpdateAsync(worldId, articleId, request, cancellationToken), Ok);

    /// <summary>Delete an article</summary>
    /// <remarks>Also deletes its relationships in both directions.</remarks>
    /// <param name="worldId">World id.</param>
    /// <param name="articleId">Article id.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="401">Not signed in.</response>
    /// <response code="403">Signed in, but not the owner of the world.</response>
    /// <response code="404">The world or article doesn't exist or isn't visible to the caller.</response>
    [Authorize]
    [HttpDelete("{articleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> Delete(Guid worldId, Guid articleId, CancellationToken cancellationToken) =>
        this.ToActionResult(await articles.DeleteAsync(worldId, articleId, cancellationToken), NoContent);
}
