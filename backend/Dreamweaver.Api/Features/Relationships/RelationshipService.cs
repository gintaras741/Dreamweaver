using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data;
using Dreamweaver.Api.Features.Worlds;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Relationships;

public interface IRelationshipService
{
    Task<Result<PagedResponse<RelationshipDto>>> ListAsync(Guid worldId, Guid articleId, RelationshipListQuery query, CancellationToken cancellationToken);

    Task<Result<RelationshipDto>> GetAsync(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken);

    Task<Result<RelationshipDto>> CreateAsync(Guid worldId, Guid articleId, RelationshipRequest request, CancellationToken cancellationToken);

    Task<Result<RelationshipDto>> UpdateAsync(Guid worldId, Guid articleId, Guid relationshipId, RelationshipRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken);
}

public sealed class RelationshipService(AppDbContext db, WorldAccess worldAccess, RelationshipLinks links) : IRelationshipService
{
    private const string DuplicateMessage = "This relationship already exists.";

    public async Task<Result<PagedResponse<RelationshipDto>>> ListAsync(Guid worldId, Guid articleId, RelationshipListQuery query, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindReadableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        if (!await ArticleExistsAsync(worldId, articleId, cancellationToken))
        {
            return Error.NotFound("Article not found.");
        }

        var relationships = db.Relationships.AsNoTracking().Where(r => r.WorldId == worldId);
        relationships = query.Direction?.ToUpperInvariant() switch
        {
            "OUTGOING" => relationships.Where(r => r.SourceArticleId == articleId),
            "INCOMING" => relationships.Where(r => r.TargetArticleId == articleId),
            _ => relationships.Where(r => r.SourceArticleId == articleId || r.TargetArticleId == articleId),
        };

        var totalCount = await relationships.CountAsync(cancellationToken);
        var rows = await relationships
            .OrderBy(r => r.Type)
            .ThenBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip(query.Skip())
            .Take(query.PageSize)
            .Select(RelationshipRow.Projection)
            .ToListAsync(cancellationToken);

        var canEdit = worldAccess.CanEdit(worldResult.Value);
        var items = rows.Select(row => row.ToDto(articleId, links.ForRelationship(row.Relationship, canEdit))).ToList();

        return new PagedResponse<RelationshipDto>(
            items, query.Page, query.PageSize, totalCount, links.ForList(worldId, articleId, query, totalCount, canEdit));
    }

    public async Task<Result<RelationshipDto>> GetAsync(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindReadableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        // Readable from either end, but it must involve the article in the URL.
        var row = await db.Relationships
            .AsNoTracking()
            .Where(r => r.Id == relationshipId && r.WorldId == worldId &&
                        (r.SourceArticleId == articleId || r.TargetArticleId == articleId))
            .Select(RelationshipRow.Projection)
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return Error.NotFound("Relationship not found.");
        }

        return row.ToDto(articleId, links.ForRelationship(row.Relationship, worldAccess.CanEdit(worldResult.Value)));
    }

    public async Task<Result<RelationshipDto>> CreateAsync(Guid worldId, Guid articleId, RelationshipRequest request, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindEditableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        if (!await ArticleExistsAsync(worldId, articleId, cancellationToken))
        {
            return Error.NotFound("Article not found.");
        }

        var relationship = new Relationship { Id = Guid.CreateVersion7(), WorldId = worldId, SourceArticleId = articleId };
        request.ApplyTo(relationship);

        if (await CheckRulesAsync(relationship, cancellationToken) is { } ruleError)
        {
            return ruleError;
        }

        db.Relationships.Add(relationship);
        if (await SaveAsync(cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return await GetAsync(worldId, articleId, relationship.Id, cancellationToken);
    }

    public async Task<Result<RelationshipDto>> UpdateAsync(Guid worldId, Guid articleId, Guid relationshipId, RelationshipRequest request, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindEditableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var relationship = await FindOwnedBySourceAsync(worldId, articleId, relationshipId, cancellationToken);
        if (relationship is null)
        {
            return Error.NotFound("Relationship not found.");
        }

        request.ApplyTo(relationship);

        if (await CheckRulesAsync(relationship, cancellationToken) is { } ruleError)
        {
            return ruleError;
        }

        if (await SaveAsync(cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return await GetAsync(worldId, articleId, relationshipId, cancellationToken);
    }

    public async Task<Result> DeleteAsync(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken)
    {
        var worldResult = await worldAccess.FindEditableAsync(worldId, cancellationToken);
        if (!worldResult.IsSuccess)
        {
            return worldResult.Error;
        }

        var relationship = await FindOwnedBySourceAsync(worldId, articleId, relationshipId, cancellationToken);
        if (relationship is null)
        {
            return Error.NotFound("Relationship not found.");
        }

        db.Relationships.Remove(relationship);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success;
    }

    /// <summary>Changes go through the source article's URL, where the relationship belongs.</summary>
    private Task<Relationship?> FindOwnedBySourceAsync(Guid worldId, Guid articleId, Guid relationshipId, CancellationToken cancellationToken) =>
        db.Relationships.SingleOrDefaultAsync(
            r => r.Id == relationshipId && r.WorldId == worldId && r.SourceArticleId == articleId,
            cancellationToken);

    private Task<bool> ArticleExistsAsync(Guid worldId, Guid articleId, CancellationToken cancellationToken) =>
        db.Articles.AnyAsync(a => a.Id == articleId && a.WorldId == worldId, cancellationToken);

    /// <summary>Business rules: 422 for an invalid target, 409 for a duplicate.</summary>
    private async Task<Error?> CheckRulesAsync(Relationship relationship, CancellationToken cancellationToken)
    {
        if (relationship.TargetArticleId == relationship.SourceArticleId)
        {
            return Error.Validation("targetArticleId", "An article can't have a relationship with itself.");
        }

        if (!await ArticleExistsAsync(relationship.WorldId, relationship.TargetArticleId, cancellationToken))
        {
            return Error.Validation("targetArticleId", "The target must be an article in the same world.");
        }

        var duplicate = await db.Relationships.AnyAsync(
            r => r.Id != relationship.Id &&
                 r.SourceArticleId == relationship.SourceArticleId &&
                 r.TargetArticleId == relationship.TargetArticleId &&
                 r.Type == relationship.Type,
            cancellationToken);

        return duplicate ? Error.Conflict("type", DuplicateMessage) : null;
    }

    /// <summary>Saves, turning a lost race on the unique index into a 409.</summary>
    private async Task<Error?> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            return Error.Conflict("type", DuplicateMessage);
        }
    }
}
