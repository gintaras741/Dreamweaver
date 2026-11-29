using System.Net;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

public sealed class RelationshipsTests(ApiFactory factory)
{
    private static string Url(Guid worldId, Guid articleId) => $"/api/worlds/{worldId}/articles/{articleId}/relationships";

    [Fact]
    public async Task List_SeededArticle_HasDirectionsRelativeToTheUrl()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync($"{Url(SeedIds.Valderia, SeedIds.JuozasII)}?pageSize=100");

        await response.ShouldBe(HttpStatusCode.OK);
        var page = await response.ReadAsync<PagedResponse<RelationshipDto>>();
        var ruled = Assert.Single(page.Items, r => r.Type == "ruled");
        Assert.Equal(RelationshipDirection.Outgoing, ruled.Direction);
        Assert.Equal(SeedIds.KingdomOfValderia, ruled.Target.Id);
        Assert.Equal((476, 501), (ruled.StartYear, ruled.EndYear));
        Assert.Contains(page.Items, r => r.Direction == RelationshipDirection.Incoming);
    }

    [Theory]
    [InlineData("outgoing", RelationshipDirection.Outgoing)]
    [InlineData("INCOMING", RelationshipDirection.Incoming)]
    public async Task List_DirectionFilter(string direction, RelationshipDirection expected)
    {
        var page = await (await factory.CreateClient(TestUser.Guest).GetUrlAsync($"{Url(SeedIds.Valderia, SeedIds.JuozasII)}?direction={direction}&pageSize=100"))
            .ReadAsync<PagedResponse<RelationshipDto>>();

        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, r => Assert.Equal(expected, r.Direction));
    }

    [Fact]
    public async Task Create_NormalisesTypeAndReturns201()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);

        var response = await client.PostJsonAsync(Url(world.Id, a.Id), new
        {
            targetArticleId = b.Id,
            type = "  Born_In ",
            description = "At dawn.",
            startYear = 10,
            endYear = 10,
        });

        await response.ShouldBe(HttpStatusCode.Created);
        var relationship = await response.ReadAsync<RelationshipDto>();
        Assert.Equal($"{Url(world.Id, a.Id)}/{relationship.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("born in", relationship.Type);
        Assert.Equal(a.Id, relationship.Source.Id);
        Assert.Equal(b.Id, relationship.Target.Id);
        Assert.Equal(RelationshipDirection.Outgoing, relationship.Direction);
        Assert.Equal("PUT", relationship.Links["update"].Method);
    }

    [Fact]
    public async Task Get_FromTargetSide_WorksAndLinksPointAtSource()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var created = await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        var response = await client.GetUrlAsync($"{Url(world.Id, b.Id)}/{created.Id}");

        await response.ShouldBe(HttpStatusCode.OK);
        var relationship = await response.ReadAsync<RelationshipDto>();
        Assert.Equal(RelationshipDirection.Incoming, relationship.Direction);
        Assert.Equal($"{Url(world.Id, a.Id)}/{created.Id}", relationship.Links["self"].Href);
    }

    [Fact]
    public async Task Get_UnderUnrelatedArticle_Returns404()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var c = await client.CreateArticleAsync(world.Id);
        var created = await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        var response = await client.GetUrlAsync($"{Url(world.Id, c.Id)}/{created.Id}");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateAndDelete_ThroughTargetUrl_Return404()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var created = await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        await (await client.PutJsonAsync($"{Url(world.Id, b.Id)}/{created.Id}", new { targetArticleId = a.Id, type = "x y" }))
            .ShouldBe(HttpStatusCode.NotFound);
        await (await client.DeleteUrlAsync($"{Url(world.Id, b.Id)}/{created.Id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_ToItself_Returns422()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);

        var response = await client.PostJsonAsync(Url(world.Id, a.Id), new { targetArticleId = a.Id, type = "ally of" });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("targetArticleId", await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Create_TargetInAnotherWorld_Returns422()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);

        var response = await client.PostJsonAsync(Url(world.Id, a.Id), new { targetArticleId = SeedIds.JuozasII, type = "ally of" });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("targetArticleId", await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Create_Duplicate_Returns409()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        await client.CreateRelationshipAsync(world.Id, a.Id, b.Id, "member of");

        var response = await client.PostJsonAsync(Url(world.Id, a.Id), new { targetArticleId = b.Id, type = "Member  Of" });

        await response.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_SameTypeOppositeDirection_IsAllowed()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        await client.CreateRelationshipAsync(world.Id, a.Id, b.Id, "ally of");

        await client.CreateRelationshipAsync(world.Id, b.Id, a.Id, "ally of");
    }

    [Theory]
    [InlineData(TestUser.Guest, HttpStatusCode.Unauthorized)]
    [InlineData(TestUser.Tomas, HttpStatusCode.Forbidden)]
    public async Task Create_WithoutPermission(TestUser user, HttpStatusCode expected)
    {
        var response = await factory.CreateClient(user).PostJsonAsync(
            Url(SeedIds.Valderia, SeedIds.JuozasII),
            new { targetArticleId = SeedIds.BattleOfTheAshenFord, type = "watched" });

        await response.ShouldBe(expected);
    }

    [Fact]
    public async Task Update_ChangesTargetAndFields()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var c = await client.CreateArticleAsync(world.Id);
        var created = await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        var response = await client.PutJsonAsync($"{Url(world.Id, a.Id)}/{created.Id}", new
        {
            targetArticleId = c.Id,
            type = "enemy of",
            startYear = 5,
            endYear = 9,
        });

        await response.ShouldBe(HttpStatusCode.OK);
        var updated = await response.ReadAsync<RelationshipDto>();
        Assert.Equal(c.Id, updated.Target.Id);
        Assert.Equal("enemy of", updated.Type);
        Assert.Equal(a.Id, updated.Source.Id);
    }

    [Fact]
    public async Task Update_InvalidYears_Returns422()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var created = await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        var response = await client.PutJsonAsync($"{Url(world.Id, a.Id)}/{created.Id}", new
        {
            targetArticleId = b.Id,
            type = "ally of",
            startYear = 9,
            endYear = 5,
        });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("endYear", await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Delete_Returns204ThenGone()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var created = await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        await (await client.DeleteUrlAsync($"{Url(world.Id, a.Id)}/{created.Id}")).ShouldBe(HttpStatusCode.NoContent);
        await (await client.GetUrlAsync($"{Url(world.Id, a.Id)}/{created.Id}")).ShouldBe(HttpStatusCode.NotFound);
    }
}
