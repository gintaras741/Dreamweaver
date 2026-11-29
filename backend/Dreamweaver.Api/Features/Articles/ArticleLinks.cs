using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Features.Articles;

/// <summary>Builds the permission-aware <c>_links</c> for articles.</summary>
public sealed class ArticleLinks(LinkGenerator linkGenerator)
{
    public const string ListRoute = "ListArticles";
    public const string GetRoute = "GetArticle";

    public string? Article(Guid worldId, Guid articleId) =>
        linkGenerator.GetPathByRouteValues(GetRoute, new { worldId, articleId });

    public IReadOnlyDictionary<string, Link> ForArticle(Guid worldId, Guid articleId, bool canEdit)
    {
        var self = Article(worldId, articleId);
        var relationships = linkGenerator.GetPathByRouteValues(RelationshipLinks.ListRoute, new { worldId, articleId });
        return new LinksBuilder()
            .Add("self", self)
            .Add("world", linkGenerator.GetPathByRouteValues(WorldLinks.GetRoute, new { worldId }))
            .Add("relationships", relationships)
            .AddIf(canEdit, "createRelationship", relationships, "POST")
            .AddIf(canEdit, "update", self, "PUT")
            .AddIf(canEdit, "delete", self, "DELETE")
            .Build();
    }

    public IReadOnlyDictionary<string, Link> ForList(Guid worldId, ArticleListQuery query, int totalCount, bool canEdit) =>
        new LinksBuilder()
            .AddPaging(
                page => linkGenerator.GetPathByRouteValues(ListRoute, new
                {
                    worldId,
                    type = query.Type,
                    search = query.Search,
                    tag = query.Tag,
                    sort = query.Sort,
                    page,
                    pageSize = query.PageSize,
                }),
                query.Page,
                query.PageSize,
                totalCount)
            .Add("world", linkGenerator.GetPathByRouteValues(WorldLinks.GetRoute, new { worldId }))
            .AddIf(canEdit, "create", linkGenerator.GetPathByRouteValues(ListRoute, new { worldId }), "POST")
            .Build();
}
