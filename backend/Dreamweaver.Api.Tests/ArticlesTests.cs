using System.Net;
using System.Text.Json;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

public sealed class ArticlesTests(ApiFactory factory)
{
    private static readonly string Valderia = $"/api/worlds/{SeedIds.Valderia}";

    [Fact]
    public async Task List_IsScopedToTheWorldAndOmitsContent()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync($"{Valderia}/articles?pageSize=100");

        await response.ShouldBe(HttpStatusCode.OK);
        var json = await response.ReadJsonAsync();
        var items = json.GetProperty("items").EnumerateArray().ToList();
        Assert.True(items.Count >= 18);
        Assert.All(items, item =>
        {
            Assert.Equal(SeedIds.Valderia, item.GetProperty("worldId").GetGuid());
            Assert.False(item.TryGetProperty("content", out _));
        });
    }

    [Fact]
    public async Task List_FiltersByTypeTagAndSearch()
    {
        var client = factory.CreateClient(TestUser.Guest);

        var events = await (await client.GetUrlAsync($"{Valderia}/articles?type=event&pageSize=100")).ReadAsync<PagedResponse<ArticleSummaryDto>>();
        var tagged = await (await client.GetUrlAsync($"{Valderia}/articles?tag=Ember%20Pact")).ReadAsync<PagedResponse<ArticleSummaryDto>>();
        var searched = await (await client.GetUrlAsync($"{Valderia}/articles?search=juozas")).ReadAsync<PagedResponse<ArticleSummaryDto>>();

        Assert.All(events.Items, a => Assert.Equal(ArticleType.Event, a.Type));
        Assert.Contains(events.Items, a => a.Id == SeedIds.BattleOfTheAshenFord);
        Assert.All(tagged.Items, a => Assert.Contains("ember pact", a.Tags));
        Assert.Contains(searched.Items, a => a.Id == SeedIds.JuozasII);
    }

    [Fact]
    public async Task List_SortByStartYear_PutsUndatedLast()
    {
        var page = await (await factory.CreateClient(TestUser.Guest).GetUrlAsync($"{Valderia}/articles?sort=startYear&pageSize=100"))
            .ReadAsync<PagedResponse<ArticleSummaryDto>>();

        var years = page.Items.Select(a => a.StartYear).ToList();
        var dated = years.TakeWhile(y => y is not null).ToList();
        Assert.Equal(dated.OrderBy(y => y), dated);
        Assert.All(years.Skip(dated.Count), y => Assert.Null(y));
    }

    [Fact]
    public async Task Get_ReturnsContentAndYears()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync($"{Valderia}/articles/{SeedIds.JuozasII}");

        await response.ShouldBe(HttpStatusCode.OK);
        var article = await response.ReadAsync<ArticleDto>();
        Assert.Equal("King Juozas II", article.Title);
        Assert.Equal(451, article.StartYear);
        Assert.Equal(500, article.EndYear);
        Assert.Equal("doc", article.Content.GetProperty("type").GetString());
        Assert.True(article.RelationshipCount > 5);
        Assert.Equal($"{Valderia}/articles/{SeedIds.JuozasII}/relationships", article.Links["relationships"].Href);
    }

    [Fact]
    public async Task Get_ArticleUnderAnotherWorldsUrl_Returns404()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync($"/api/worlds/{SeedIds.HollowStars}/articles/{SeedIds.JuozasII}");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_ArticleInPrivateWorld_Returns404ForOthers()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync(visibility: WorldVisibility.Private);
        var article = await client.CreateArticleAsync(world.Id);

        var response = await factory.CreateClient(TestUser.Tomas).GetUrlAsync($"/api/worlds/{world.Id}/articles/{article.Id}");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_StoresEverythingAndNormalisesTags()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var content = JsonDocument.Parse("""{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"Hi 👋"}]}]}""").RootElement;

        var response = await client.PostJsonAsync($"/api/worlds/{world.Id}/articles", new
        {
            title = "  Mara Kettle ",
            type = "Character",
            summary = "Builds stills.",
            content,
            startYear = -12,
            endYear = 40,
            tags = new[] { " Engineer ", "REBEL", "engineer" },
            coverImageUrl = "/images/mara.jpg",
        });

        await response.ShouldBe(HttpStatusCode.Created);
        var article = await response.ReadAsync<ArticleDto>();
        Assert.Equal($"/api/worlds/{world.Id}/articles/{article.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Mara Kettle", article.Title);
        Assert.Equal(["engineer", "rebel"], article.Tags);
        Assert.Equal(-12, article.StartYear);
        Assert.Equal("Hi 👋", article.Content.GetProperty("content")[0].GetProperty("content")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task Create_WithoutContent_UsesEmptyDocument()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var article = await client.CreateArticleAsync(world.Id);

        Assert.Equal("doc", article.Content.GetProperty("type").GetString());
    }

    [Fact]
    public async Task Create_DuplicateTitleIgnoringCase_Returns409()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        await client.CreateArticleAsync(world.Id, "The Ashen Ford");

        var response = await client.PostJsonAsync($"/api/worlds/{world.Id}/articles", new { title = "the ashen FORD ", type = "Place" });

        await response.ShouldBe(HttpStatusCode.Conflict);
        Assert.Contains("title", await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Create_SameTitleInAnotherWorld_IsAllowed()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        await client.CreateArticleAsync(world.Id, "King Juozas II");
    }

    [Fact]
    public async Task Create_InvalidFields_Returns422WithFieldErrors()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var response = await client.PostJsonAsync($"/api/worlds/{world.Id}/articles", new
        {
            title = "",
            startYear = 500,
            endYear = 400,
            tags = Enumerable.Range(0, 11).Select(i => $"tag{i}").ToArray(),
            coverImageUrl = "javascript:alert(1)",
        });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var fields = await response.ErrorFieldsAsync();
        Assert.Contains("title", fields);
        Assert.Contains("type", fields);
        Assert.Contains("endYear", fields);
        Assert.Contains("tags", fields);
        Assert.Contains("coverImageUrl", fields);
    }

    [Theory]
    [InlineData(TestUser.Guest, HttpStatusCode.Unauthorized)]
    [InlineData(TestUser.Tomas, HttpStatusCode.Forbidden)]
    [InlineData(TestUser.Admin, HttpStatusCode.Created)]
    public async Task Create_InSomeoneElsesPublicWorld(TestUser user, HttpStatusCode expected)
    {
        var world = await factory.CreateClient(TestUser.Mira).CreateWorldAsync();

        var response = await factory.CreateClient(user).PostJsonAsync($"/api/worlds/{world.Id}/articles", new { title = "Intruder", type = "Lore" });

        await response.ShouldBe(expected);
    }

    [Fact]
    public async Task Create_InSomeoneElsesPrivateWorld_Returns404()
    {
        var response = await factory.CreateClient(TestUser.Tomas)
            .PostJsonAsync($"/api/worlds/{SeedIds.DrownedArchive}/articles", new { title = "Intruder", type = "Lore" });

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_ReplacesFields()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var article = await client.CreateArticleAsync(world.Id, "Old title");

        var response = await client.PutJsonAsync($"/api/worlds/{world.Id}/articles/{article.Id}", new
        {
            title = "New title",
            type = "Place",
            startYear = 10,
        });

        await response.ShouldBe(HttpStatusCode.OK);
        var updated = await response.ReadAsync<ArticleDto>();
        Assert.Equal("New title", updated.Title);
        Assert.Equal(ArticleType.Place, updated.Type);
        Assert.Equal(10, updated.StartYear);
    }

    [Fact]
    public async Task Update_KeepingOwnTitle_IsNotAConflict()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var article = await client.CreateArticleAsync(world.Id, "Same");

        var response = await client.PutJsonAsync($"/api/worlds/{world.Id}/articles/{article.Id}", new { title = "SAME", type = "Lore" });

        await response.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Delete_RemovesRelationshipsInBothDirections()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var a = await client.CreateArticleAsync(world.Id);
        var b = await client.CreateArticleAsync(world.Id);
        var c = await client.CreateArticleAsync(world.Id);
        await client.CreateRelationshipAsync(world.Id, a.Id, b.Id);
        await client.CreateRelationshipAsync(world.Id, c.Id, b.Id);

        await (await client.DeleteUrlAsync($"/api/worlds/{world.Id}/articles/{b.Id}")).ShouldBe(HttpStatusCode.NoContent);

        var updatedWorld = await (await client.GetUrlAsync($"/api/worlds/{world.Id}")).ReadAsync<WorldDto>();
        Assert.Equal(2, updatedWorld.ArticleCount);
        Assert.Equal(0, updatedWorld.RelationshipCount);
    }
}
