using Dreamweaver.Api.Common;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Graph;

namespace Dreamweaver.Api.Features.Worlds;

/// <summary>Builds the permission-aware <c>_links</c> for worlds.</summary>
public sealed class WorldLinks(LinkGenerator linkGenerator)
{
    public const string ListRoute = "ListWorlds";
    public const string GetRoute = "GetWorld";

    public string? World(Guid worldId) => linkGenerator.GetPathByRouteValues(GetRoute, new { worldId });

    public IReadOnlyDictionary<string, Link> ForWorld(Guid worldId, bool canEdit)
    {
        var self = World(worldId);
        return new LinksBuilder()
            .Add("self", self)
            .Add("articles", linkGenerator.GetPathByRouteValues(ArticleLinks.ListRoute, new { worldId }))
            .Add("graph", linkGenerator.GetPathByRouteValues(GraphController.GetRoute, new { worldId }))
            .AddIf(canEdit, "createArticle", linkGenerator.GetPathByRouteValues(ArticleLinks.ListRoute, new { worldId }), "POST")
            .AddIf(canEdit, "update", self, "PUT")
            .AddIf(canEdit, "delete", self, "DELETE")
            .Build();
    }

    public IReadOnlyDictionary<string, Link> ForList(WorldListQuery query, int totalCount, bool canCreate) =>
        new LinksBuilder()
            .AddPaging(
                page => linkGenerator.GetPathByRouteValues(ListRoute, new
                {
                    scope = query.Scope,
                    search = query.Search,
                    genre = query.Genre,
                    sort = query.Sort,
                    page,
                    pageSize = query.PageSize,
                }),
                query.Page,
                query.PageSize,
                totalCount)
            .AddIf(canCreate, "create", linkGenerator.GetPathByRouteValues(ListRoute, null), "POST")
            .Build();
}
