using Dreamweaver.Api.Common;

namespace Dreamweaver.Api.Features.Users;

/// <summary>Builds <c>_links</c> for the admin user list.</summary>
public sealed class UserLinks(LinkGenerator linkGenerator)
{
    public const string ListRoute = "ListUsers";
    public const string RoleRoute = "ChangeUserRole";
    public const string DeleteRoute = "DeleteUser";

    /// <summary>Admins can't change their own role or delete themselves, so those links are left out for "me".</summary>
    public IReadOnlyDictionary<string, Link> ForUser(Guid userId, bool isCurrentUser) =>
        new LinksBuilder()
            .AddIf(!isCurrentUser, "changeRole", linkGenerator.GetPathByRouteValues(RoleRoute, new { userId }), "PUT")
            .AddIf(!isCurrentUser, "delete", linkGenerator.GetPathByRouteValues(DeleteRoute, new { userId }), "DELETE")
            .Build();

    public IReadOnlyDictionary<string, Link> ForList(UserListQuery query, int totalCount) =>
        new LinksBuilder()
            .AddPaging(
                page => linkGenerator.GetPathByRouteValues(ListRoute, new { search = query.Search, page, pageSize = query.PageSize }),
                query.Page,
                query.PageSize,
                totalCount)
            .Build();
}
