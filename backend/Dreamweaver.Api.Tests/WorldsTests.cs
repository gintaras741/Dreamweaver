using System.Net;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Worlds;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

public sealed class WorldsTests(ApiFactory factory)
{
    [Fact]
    public async Task List_PublicScope_ShowsOnlyPublicWorlds()
    {
        var client = factory.CreateClient(TestUser.Guest);

        var response = await client.GetUrlAsync("/api/worlds?pageSize=100");

        await response.ShouldBe(HttpStatusCode.OK);
        var page = await response.ReadAsync<PagedResponse<WorldSummaryDto>>();
        Assert.All(page.Items, w => Assert.Equal(WorldVisibility.Public, w.Visibility));
        Assert.Contains(page.Items, w => w.Id == SeedIds.Valderia);
        Assert.DoesNotContain(page.Items, w => w.Id == SeedIds.DrownedArchive);
        Assert.DoesNotContain(page.Items, w => w.Id == SeedIds.Thornbury);
    }

    [Fact]
    public async Task List_SearchAndGenre_Filter()
    {
        var client = factory.CreateClient(TestUser.Guest);

        var bySearch = await (await client.GetUrlAsync("/api/worlds?search=river%20kingdom")).ReadAsync<PagedResponse<WorldSummaryDto>>();
        var byGenre = await (await client.GetUrlAsync("/api/worlds?genre=SCI-FI")).ReadAsync<PagedResponse<WorldSummaryDto>>();

        Assert.Equal(SeedIds.Valderia, Assert.Single(bySearch.Items).Id);
        Assert.Equal(SeedIds.HollowStars, Assert.Single(byGenre.Items).Id);
    }

    [Fact]
    public async Task List_PagingLinks_KeepFilters()
    {
        var client = factory.CreateClient(TestUser.Guest);

        var page = await (await client.GetUrlAsync("/api/worlds?sort=name&pageSize=1&page=2")).ReadAsync<PagedResponse<WorldSummaryDto>>();

        Assert.Equal("/api/worlds?sort=name&page=2&pageSize=1", page.Links["self"].Href);
        Assert.Equal("/api/worlds?sort=name&page=1&pageSize=1", page.Links["prev"].Href);
        Assert.Equal("/api/worlds?sort=name&page=3&pageSize=1", page.Links["next"].Href);
        Assert.False(page.Links.ContainsKey("create"));
    }

    [Theory]
    [InlineData(TestUser.Guest, "mine", HttpStatusCode.Unauthorized)]
    [InlineData(TestUser.Guest, "all", HttpStatusCode.Unauthorized)]
    [InlineData(TestUser.Mira, "all", HttpStatusCode.Forbidden)]
    [InlineData(TestUser.Mira, "mine", HttpStatusCode.OK)]
    [InlineData(TestUser.Admin, "all", HttpStatusCode.OK)]
    public async Task List_Scopes_RespectRoles(TestUser user, string scope, HttpStatusCode expected)
    {
        var response = await factory.CreateClient(user).GetUrlAsync($"/api/worlds?scope={scope}");

        await response.ShouldBe(expected);
    }

    [Fact]
    public async Task List_MineScope_IncludesOwnPrivateWorlds()
    {
        var page = await (await factory.CreateClient(TestUser.Mira).GetUrlAsync("/api/worlds?scope=mine&pageSize=100"))
            .ReadAsync<PagedResponse<WorldSummaryDto>>();

        Assert.Contains(page.Items, w => w.Id == SeedIds.DrownedArchive);
        Assert.All(page.Items, w => Assert.Equal(SeedIds.Mira, w.Owner.Id));
    }

    [Fact]
    public async Task Get_ReturnsCountsOwnerAndLinks()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync($"/api/worlds/{SeedIds.Valderia}");

        await response.ShouldBe(HttpStatusCode.OK);
        var world = await response.ReadAsync<WorldDto>();
        Assert.Equal("Valderia", world.Name);
        Assert.Equal(SeedIds.Mira, world.Owner.Id);
        Assert.True(world.ArticleCount >= 18);
        Assert.True(world.RelationshipCount >= 30);
        Assert.Equal($"/api/worlds/{SeedIds.Valderia}", world.Links["self"].Href);
        Assert.False(world.Links.ContainsKey("update"));
    }

    [Theory]
    [InlineData(TestUser.Guest, HttpStatusCode.NotFound)]
    [InlineData(TestUser.Tomas, HttpStatusCode.NotFound)]
    [InlineData(TestUser.Mira, HttpStatusCode.OK)]
    [InlineData(TestUser.Admin, HttpStatusCode.OK)]
    public async Task Get_PrivateWorld_OnlyOwnerAndAdmin(TestUser user, HttpStatusCode expected)
    {
        var response = await factory.CreateClient(user).GetUrlAsync($"/api/worlds/{SeedIds.DrownedArchive}");

        await response.ShouldBe(expected);
    }

    [Fact]
    public async Task Get_UnknownWorld_Returns404()
    {
        var response = await factory.CreateClient(TestUser.Mira).GetUrlAsync($"/api/worlds/{Guid.NewGuid()}");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_Returns201WithLocationAndOwnerLinks()
    {
        var client = factory.CreateClient(TestUser.Mira);

        var response = await client.PostJsonAsync("/api/worlds", new
        {
            name = "  Saltmarsh  ",
            summary = "Fog and smugglers.",
            genre = "low fantasy",
            visibility = "Public",
            accentColor = "#2f5d62",
            coverImageUrl = "https://example.com/cover.jpg",
        });

        await response.ShouldBe(HttpStatusCode.Created);
        var world = await response.ReadAsync<WorldDto>();
        Assert.Equal($"/api/worlds/{world.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Saltmarsh", world.Name);
        Assert.Equal("#2F5D62", world.AccentColor);
        Assert.Equal(SeedIds.Mira, world.Owner.Id);
        Assert.Equal(0, world.ArticleCount);
        Assert.Equal("PUT", world.Links["update"].Method);
        Assert.Equal("DELETE", world.Links["delete"].Method);
    }

    [Fact]
    public async Task Create_Defaults_PrivateAndDefaultAccent()
    {
        var response = await factory.CreateClient(TestUser.Mira).PostJsonAsync("/api/worlds", new { name = "Defaults", summary = "" });

        var world = await response.ReadAsync<WorldDto>();
        Assert.Equal(WorldVisibility.Private, world.Visibility);
        Assert.Equal(World.DefaultAccentColor, world.AccentColor);
    }

    [Fact]
    public async Task Create_AsGuest_Returns401()
    {
        var response = await factory.CreateClient(TestUser.Guest).PostJsonAsync("/api/worlds", new { name = "Nope", summary = "" });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Update_ByOwner_ReplacesFields()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var response = await client.PutJsonAsync($"/api/worlds/{world.Id}", new
        {
            name = "Renamed",
            summary = "New summary",
            visibility = "Private",
        });

        await response.ShouldBe(HttpStatusCode.OK);
        var updated = await response.ReadAsync<WorldDto>();
        Assert.Equal("Renamed", updated.Name);
        Assert.Equal(WorldVisibility.Private, updated.Visibility);
        Assert.Null(updated.Genre);
    }

    [Theory]
    [InlineData(TestUser.Tomas, HttpStatusCode.Forbidden)]
    [InlineData(TestUser.Guest, HttpStatusCode.Unauthorized)]
    [InlineData(TestUser.Admin, HttpStatusCode.OK)]
    public async Task Update_PublicWorldOfSomeoneElse(TestUser user, HttpStatusCode expected)
    {
        var world = await factory.CreateClient(TestUser.Mira).CreateWorldAsync();

        var response = await factory.CreateClient(user).PutJsonAsync($"/api/worlds/{world.Id}", new { name = "Taken over", summary = "" });

        await response.ShouldBe(expected);
    }

    [Fact]
    public async Task Update_PrivateWorldOfSomeoneElse_Returns404()
    {
        var world = await factory.CreateClient(TestUser.Mira).CreateWorldAsync(visibility: WorldVisibility.Private);

        var response = await factory.CreateClient(TestUser.Tomas).PutJsonAsync($"/api/worlds/{world.Id}", new { name = "Mine now", summary = "" });

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_RemovesWorldAndContent()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);

        var response = await client.DeleteUrlAsync($"/api/worlds/{world.Id}");

        await response.ShouldBe(HttpStatusCode.NoContent);
        await (await client.GetUrlAsync($"/api/worlds/{world.Id}")).ShouldBe(HttpStatusCode.NotFound);
        await (await client.GetUrlAsync($"/api/worlds/{world.Id}/articles/{a.Id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ByAnotherMember_Returns403()
    {
        var world = await factory.CreateClient(TestUser.Mira).CreateWorldAsync();

        var response = await factory.CreateClient(TestUser.Tomas).DeleteUrlAsync($"/api/worlds/{world.Id}");

        await response.ShouldBe(HttpStatusCode.Forbidden);
    }
}
