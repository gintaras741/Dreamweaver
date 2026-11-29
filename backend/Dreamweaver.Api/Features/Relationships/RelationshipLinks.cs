using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Features.Relationships;

/// <summary>Builds the permission-aware <c>_links</c> for relationships.</summary>
public sealed class RelationshipLinks(LinkGenerator linkGenerator)
{
    public const string ListRoute = "ListRelationships";
    public const string GetRoute = "GetRelationship";

    /// <summary>Links always use the source article's URL, since that's where the relationship lives.</summary>
    public IReadOnlyDictionary<string, Link> ForRelationship(Relationship relationship, bool canEdit)
    {
        var worldId = relationship.WorldId;
        var self = linkGenerator.GetPathByRouteValues(GetRoute, new
        {
            worldId,
            articleId = relationship.SourceArticleId,
            relationshipId = relationship.Id,
        });

        return new LinksBuilder()
            .Add("self", self)
            .Add("source", linkGenerator.GetPathByRouteValues(ArticleLinks.GetRoute, new { worldId, articleId = relationship.SourceArticleId }))
            .Add("target", linkGenerator.GetPathByRouteValues(ArticleLinks.GetRoute, new { worldId, articleId = relationship.TargetArticleId }))
            .Add("world", linkGenerator.GetPathByRouteValues(WorldLinks.GetRoute, new { worldId }))
            .AddIf(canEdit, "update", self, "PUT")
            .AddIf(canEdit, "delete", self, "DELETE")
            .Build();
    }

    public IReadOnlyDictionary<string, Link> ForList(Guid worldId, Guid articleId, RelationshipListQuery query, int totalCount, bool canEdit) =>
        new LinksBuilder()
            .AddPaging(
                page => linkGenerator.GetPathByRouteValues(ListRoute, new
                {
                    worldId,
                    articleId,
                    direction = query.Direction,
                    page,
                    pageSize = query.PageSize,
                }),
                query.Page,
                query.PageSize,
                totalCount)
            .Add("article", linkGenerator.GetPathByRouteValues(ArticleLinks.GetRoute, new { worldId, articleId }))
            .AddIf(canEdit, "create", linkGenerator.GetPathByRouteValues(ListRoute, new { worldId, articleId }), "POST")
            .Build();
}
