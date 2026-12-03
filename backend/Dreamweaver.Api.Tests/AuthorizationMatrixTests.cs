using System.Net;
using Dreamweaver.Api.Features.Worlds;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

/// <summary>
/// The authorization matrix from the spec, cell by cell. "Owner" is Mira (who creates a fresh world for each
/// case), "Member" is Tomas (signed in but not the owner).
/// </summary>
public sealed class AuthorizationMatrixTests(ApiFactory factory)
{
    public enum Actor
    {
        Guest,
        Member,
        Owner,
        Admin,
    }

    public enum Action
    {
        ReadPublicWorld,
        ReadPrivateWorld,
        ListPublicArticles,
        ReadPrivateArticles,
        CreateWorld,
        UpdateWorld,
        DeleteWorld,
        CreateArticle,
        CreateArticleInPrivateWorld,
        UpdateArticle,
        DeleteArticle,
        CreateRelationship,
        UpdateRelationship,
        DeleteRelationship,
        ListUsers,
    }

    public static TheoryData<Action, Actor, HttpStatusCode> Matrix() => new()
    {
        { Action.ReadPublicWorld, Actor.Guest, HttpStatusCode.OK },
        { Action.ReadPublicWorld, Actor.Member, HttpStatusCode.OK },
        { Action.ReadPublicWorld, Actor.Owner, HttpStatusCode.OK },
        { Action.ReadPublicWorld, Actor.Admin, HttpStatusCode.OK },
        { Action.ListPublicArticles, Actor.Guest, HttpStatusCode.OK },
        { Action.ListPublicArticles, Actor.Member, HttpStatusCode.OK },

        { Action.ReadPrivateWorld, Actor.Guest, HttpStatusCode.NotFound },
        { Action.ReadPrivateWorld, Actor.Member, HttpStatusCode.NotFound },
        { Action.ReadPrivateWorld, Actor.Owner, HttpStatusCode.OK },
        { Action.ReadPrivateWorld, Actor.Admin, HttpStatusCode.OK },
        { Action.ReadPrivateArticles, Actor.Guest, HttpStatusCode.NotFound },
        { Action.ReadPrivateArticles, Actor.Member, HttpStatusCode.NotFound },
        { Action.ReadPrivateArticles, Actor.Owner, HttpStatusCode.OK },
        { Action.ReadPrivateArticles, Actor.Admin, HttpStatusCode.OK },

        { Action.CreateWorld, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.CreateWorld, Actor.Member, HttpStatusCode.Created },
        { Action.CreateWorld, Actor.Admin, HttpStatusCode.Created },

        { Action.UpdateWorld, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.UpdateWorld, Actor.Member, HttpStatusCode.Forbidden },
        { Action.UpdateWorld, Actor.Owner, HttpStatusCode.OK },
        { Action.UpdateWorld, Actor.Admin, HttpStatusCode.OK },
        { Action.DeleteWorld, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.DeleteWorld, Actor.Member, HttpStatusCode.Forbidden },
        { Action.DeleteWorld, Actor.Owner, HttpStatusCode.NoContent },
        { Action.DeleteWorld, Actor.Admin, HttpStatusCode.NoContent },

        { Action.CreateArticle, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.CreateArticle, Actor.Member, HttpStatusCode.Forbidden },
        { Action.CreateArticle, Actor.Owner, HttpStatusCode.Created },
        { Action.CreateArticle, Actor.Admin, HttpStatusCode.Created },
        { Action.CreateArticleInPrivateWorld, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.CreateArticleInPrivateWorld, Actor.Member, HttpStatusCode.NotFound },
        { Action.CreateArticleInPrivateWorld, Actor.Owner, HttpStatusCode.Created },
        { Action.CreateArticleInPrivateWorld, Actor.Admin, HttpStatusCode.Created },
        { Action.UpdateArticle, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.UpdateArticle, Actor.Member, HttpStatusCode.Forbidden },
        { Action.UpdateArticle, Actor.Owner, HttpStatusCode.OK },
        { Action.UpdateArticle, Actor.Admin, HttpStatusCode.OK },
        { Action.DeleteArticle, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.DeleteArticle, Actor.Member, HttpStatusCode.Forbidden },
        { Action.DeleteArticle, Actor.Owner, HttpStatusCode.NoContent },
        { Action.DeleteArticle, Actor.Admin, HttpStatusCode.NoContent },

        { Action.CreateRelationship, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.CreateRelationship, Actor.Member, HttpStatusCode.Forbidden },
        { Action.CreateRelationship, Actor.Owner, HttpStatusCode.Created },
        { Action.CreateRelationship, Actor.Admin, HttpStatusCode.Created },
        { Action.UpdateRelationship, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.UpdateRelationship, Actor.Member, HttpStatusCode.Forbidden },
        { Action.UpdateRelationship, Actor.Owner, HttpStatusCode.OK },
        { Action.UpdateRelationship, Actor.Admin, HttpStatusCode.OK },
        { Action.DeleteRelationship, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.DeleteRelationship, Actor.Member, HttpStatusCode.Forbidden },
        { Action.DeleteRelationship, Actor.Owner, HttpStatusCode.NoContent },
        { Action.DeleteRelationship, Actor.Admin, HttpStatusCode.NoContent },

        { Action.ListUsers, Actor.Guest, HttpStatusCode.Unauthorized },
        { Action.ListUsers, Actor.Member, HttpStatusCode.Forbidden },
        { Action.ListUsers, Actor.Owner, HttpStatusCode.Forbidden },
        { Action.ListUsers, Actor.Admin, HttpStatusCode.OK },
    };

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Matrix_Cell(Action action, Actor actor, HttpStatusCode expected)
    {
        var owner = factory.CreateClient(TestUser.Mira);
        var visibility = action is Action.ReadPrivateWorld or Action.ReadPrivateArticles or Action.CreateArticleInPrivateWorld
            ? WorldVisibility.Private
            : WorldVisibility.Public;
        var world = await owner.CreateWorldAsync(visibility: visibility);
        var a = await owner.CreateArticleAsync(world.Id);
        var b = await owner.CreateArticleAsync(world.Id);
        var relationship = await owner.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        var client = factory.CreateClient(actor switch
        {
            Actor.Member => TestUser.Tomas,
            Actor.Owner => TestUser.Mira,
            Actor.Admin => TestUser.Admin,
            _ => TestUser.Guest,
        });

        var w = $"/api/worlds/{world.Id}";
        var rel = $"{w}/articles/{a.Id}/relationships";
        var response = action switch
        {
            Action.ReadPublicWorld or Action.ReadPrivateWorld => await client.GetUrlAsync(w),
            Action.ListPublicArticles or Action.ReadPrivateArticles => await client.GetUrlAsync($"{w}/articles"),
            Action.CreateWorld => await client.PostJsonAsync("/api/worlds", new { name = "Matrix world", summary = "" }),
            Action.UpdateWorld => await client.PutJsonAsync(w, new { name = "Updated", summary = "", visibility = "Public" }),
            Action.DeleteWorld => await client.DeleteUrlAsync(w),
            Action.CreateArticle or Action.CreateArticleInPrivateWorld => await client.PostJsonAsync($"{w}/articles", new { title = "Matrix article", type = "Lore" }),
            Action.UpdateArticle => await client.PutJsonAsync($"{w}/articles/{a.Id}", new { title = "Updated article", type = "Lore" }),
            Action.DeleteArticle => await client.DeleteUrlAsync($"{w}/articles/{a.Id}"),
            Action.CreateRelationship => await client.PostJsonAsync(rel, new { targetArticleId = b.Id, type = "matrix test" }),
            Action.UpdateRelationship => await client.PutJsonAsync($"{rel}/{relationship.Id}", new { targetArticleId = b.Id, type = "updated" }),
            Action.DeleteRelationship => await client.DeleteUrlAsync($"{rel}/{relationship.Id}"),
            Action.ListUsers => await client.GetUrlAsync("/api/users"),
            _ => throw new ArgumentOutOfRangeException(nameof(action)),
        };

        await response.ShouldBe(expected);
    }
}
