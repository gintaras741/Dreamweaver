using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Worlds;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Articles;

public interface IArticleService
{
    Task<Result<PagedResponse<ArticleSummaryDto>>> ListAsync(Guid worldId, ArticleListQuery query, CancellationToken cancellationToken);

    Task<Result<ArticleDto>> GetAsync(Guid worldId, Guid articleId, CancellationToken cancellationToken);

    Task<Result<ArticleDto>> CreateAsync(Guid worldId, ArticleRequest request, CancellationToken cancellationToken);

    Task<Result<ArticleDto>> UpdateAsync(Guid worldId, Guid articleId, ArticleRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid worldId, Guid articleId, CancellationToken cancellationToken);
}

public sealed class ArticleService(AppDbContext db, WorldAccess worldAccess, ArticleLinks links) : IArticleService
{
    private const string DuplicateTitleMessage = "An article with this title already exists in this world.";

    public async Task<Result<PagedResponse<ArticleSummaryDto>>> ListAsync(Guid worldId, ArticleListQuery query, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindReadableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var articles = db.Articles.AsNoTracking().Where(a => a.WorldId == worldId);

        if (query.ParsedType is { } type)
        {
            articles = articles.Where(a => a.Type == type);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = SearchPattern.Contains(query.Search);
            articles = articles.Where(a =>
                EF.Functions.ILike(a.Title, pattern, SearchPattern.EscapeCharacter) ||
                (a.Summary != null && EF.Functions.ILike(a.Summary, pattern, SearchPattern.EscapeCharacter)) ||
                a.Tags.Any(tag => EF.Functions.ILike(tag, pattern, SearchPattern.EscapeCharacter)));
        }

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            var tag = query.Tag.Trim().ToLowerInvariant();
            articles = articles.Where(a => a.Tags.Contains(tag));
        }

        var totalCount = await articles.CountAsync(cancellationToken);

        var ordered = query.Sort?.ToUpperInvariant() switch
        {
            "UPDATED" => articles.OrderByDescending(a => a.UpdatedAt).ThenBy(a => a.Id),
            "STARTYEAR" => articles.OrderBy(a => a.StartYear == null).ThenBy(a => a.StartYear).ThenBy(a => a.Title),
            _ => articles.OrderBy(a => a.Title).ThenBy(a => a.Id),
        };

        var page = await ordered.Skip(query.Skip()).Take(query.PageSize).ToListAsync(cancellationToken);
        var canEdit = worldAccess.CanEdit(worldResult.Value);

        var items = page
            .Select(a => ArticleSummaryDto.From(a, links.ForArticle(worldId, a.Id, canEdit)))
            .ToList();

        return new PagedResponse<ArticleSummaryDto>(
            items, query.Page, query.PageSize, totalCount, links.ForList(worldId, query, totalCount, canEdit));
    }

    public async Task<Result<ArticleDto>> GetAsync(Guid worldId, Guid articleId, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindReadableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var row = await db.Articles
            .AsNoTracking()
            .Where(a => a.Id == articleId && a.WorldId == worldId)
            .Select(a => new
            {
                Article = a,
                RelationshipCount = db.Relationships.Count(r => r.SourceArticleId == a.Id || r.TargetArticleId == a.Id),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return Error.NotFound("Article not found.");
        }

        var canEdit = worldAccess.CanEdit(worldResult.Value);
        return ArticleDto.From(row.Article, row.RelationshipCount, links.ForArticle(worldId, articleId, canEdit));
    }

    public async Task<Result<ArticleDto>> CreateAsync(Guid worldId, ArticleRequest request, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindEditableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        if (await TitleTakenAsync(worldId, request.Title, exceptArticleId: null, cancellationToken))
        {
            return Error.Conflict("title", DuplicateTitleMessage);
        }

        var article = new Article { Id = Guid.CreateVersion7(), WorldId = worldId };
        request.ApplyTo(article);
        db.Articles.Add(article);

        if (await SaveAsync(cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return await GetAsync(worldId, article.Id, cancellationToken);
    }

    public async Task<Result<ArticleDto>> UpdateAsync(Guid worldId, Guid articleId, ArticleRequest request, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindEditableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var article = await db.Articles.SingleOrDefaultAsync(a => a.Id == articleId && a.WorldId == worldId, cancellationToken);
        if (article is null)
        {
            return Error.NotFound("Article not found.");
        }

        if (await TitleTakenAsync(worldId, request.Title, exceptArticleId: articleId, cancellationToken))
        {
            return Error.Conflict("title", DuplicateTitleMessage);
        }

        request.ApplyTo(article);

        if (await SaveAsync(cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return await GetAsync(worldId, articleId, cancellationToken);
    }

    public async Task<Result> DeleteAsync(Guid worldId, Guid articleId, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindEditableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var article = await db.Articles.SingleOrDefaultAsync(a => a.Id == articleId && a.WorldId == worldId, cancellationToken);
        if (article is null)
        {
            return Error.NotFound("Article not found.");
        }

        // Relationships in both directions are removed by ON DELETE CASCADE.
        db.Articles.Remove(article);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success;
    }

    private Task<bool> TitleTakenAsync(Guid worldId, string title, Guid? exceptArticleId, CancellationToken cancellationToken)
    {
        var normalized = Article.NormalizeTitle(title);
        return db.Articles.AnyAsync(
            a => a.WorldId == worldId && a.NormalizedTitle == normalized && a.Id != exceptArticleId,
            cancellationToken);
    }

    /// <summary>Saves, turning a lost race on the unique title index into a 409.</summary>
    private async Task<Error?> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            return Error.Conflict("title", DuplicateTitleMessage);
        }
    }
}
