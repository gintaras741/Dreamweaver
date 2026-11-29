using System.Net;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

/// <summary>Input people will throw at the API during the defence. None of it may produce a 500.</summary>
public sealed class HostileInputTests(ApiFactory factory)
{
    private static readonly string ValderiaArticles = $"/api/worlds/{SeedIds.Valderia}/articles";
    private static readonly string JuozasRelationships = $"{ValderiaArticles}/{SeedIds.JuozasII}/relationships";

    [Theory]
    [InlineData("/api/worlds?page=0")]
    [InlineData("/api/worlds?page=-1")]
    [InlineData("/api/worlds?pageSize=0")]
    [InlineData("/api/worlds?pageSize=100000")]
    [InlineData("/api/worlds?page=2147483647")]
    [InlineData("/api/worlds?sort=popularity")]
    [InlineData("/api/worlds?scope=everyone")]
    [InlineData("/api/worlds/b0000000-0000-0000-0000-000000000001/articles?type=Dragon")]
    [InlineData("/api/worlds/b0000000-0000-0000-0000-000000000001/articles?sort=random")]
    [InlineData("/api/worlds/b0000000-0000-0000-0000-000000000001/articles/c0000000-0000-0000-0000-000000000001/relationships?direction=sideways")]
    public async Task OutOfRangeOrUnknownQueryValues_Return422(string url)
    {
        var response = await factory.CreateClient(TestUser.Mira).GetUrlAsync(url);

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task UnknownSort_ListsAllowedValues()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync("/api/worlds?sort=popularity");

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("updated, name", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/api/worlds?page=abc")]
    [InlineData("/api/worlds?pageSize=1.5")]
    [InlineData("/api/worlds?page=99999999999")]
    public async Task UnparseableQueryValues_Return400(string url)
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync(url);

        await response.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("""{"title":"x","type":"Lore","startYear":2147483648}""")]
    [InlineData("""{"title":"x","type":"Lore","startYear":1.5}""")]
    [InlineData("""{"title":"x","type":"Lore","startYear":"500"}""")]
    [InlineData("""{"title":"x","type":"Dragon"}""")]
    [InlineData("""{"title":"x","type":3}""")]
    [InlineData("""{"title":"x","type":"Lore","tags":"one"}""")]
    [InlineData("""{"title":"\ud800","type":"Lore"}""")]
    [InlineData("""{"title": """)]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("")]
    public async Task MalformedArticleBodies_Return400(string body)
    {
        var response = await factory.CreateClient(TestUser.Mira).SendRawAsync(HttpMethod.Post, ValderiaArticles, body);

        await response.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MissingBody_Returns400()
    {
        var response = await factory.CreateClient(TestUser.Mira).SendRawAsync(HttpMethod.Post, "/api/worlds", body: null);

        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnsupportedMediaType);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task UnknownFields_AreIgnored()
    {
        var response = await factory.CreateClient(TestUser.Mira).SendRawAsync(
            HttpMethod.Post,
            "/api/worlds",
            """{"name":"Extra fields","summary":"","ownerId":"a0000000-0000-0000-0000-000000000003","isAdmin":true}""");

        await response.ShouldBe(HttpStatusCode.Created);
        var json = await response.ReadJsonAsync();
        Assert.Equal(SeedIds.Mira, json.GetProperty("owner").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task VeryLongStrings_Return422()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var response = await client.PostJsonAsync($"/api/worlds/{world.Id}/articles", new
        {
            title = new string('a', 100_000),
            type = "Lore",
            summary = new string('b', 100_000),
        });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var fields = await response.ErrorFieldsAsync();
        Assert.Contains("title", fields);
        Assert.Contains("summary", fields);
    }

    [Theory]
    [InlineData("'; DROP TABLE articles; --")]
    [InlineData("Robert\"); DELETE FROM worlds;--")]
    [InlineData("🐉 Žalgiris – Ąžuolas 龍")]
    [InlineData("<script>alert(1)</script>")]
    public async Task OddButValidText_IsStoredVerbatim(string title)
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var article = await client.CreateArticleAsync(world.Id, title);

        var fetched = await (await client.GetUrlAsync($"/api/worlds/{world.Id}/articles/{article.Id}")).ReadAsync<ArticleDto>();
        Assert.Equal(title, fetched.Title);
    }

    [Fact]
    public async Task NullCharacter_Returns422()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var response = await client.SendRawAsync(HttpMethod.Post, $"/api/worlds/{world.Id}/articles", """{"title":"a\u0000b","type":"Lore"}""");

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("title", await response.ErrorFieldsAsync());
    }

    [Theory]
    [InlineData("\"just text\"")]
    [InlineData("[]")]
    [InlineData("{\"type\":\"paragraph\"}")]
    [InlineData("{\"type\":\"doc\",\"content\":\"nope\"}")]
    [InlineData("{\"type\":\"doc\",\"content\":[{\"type\":\"text\",\"text\":\"\\u0000\"}]}")]
    public async Task ContentThatIsNotATiptapDocument_Returns422(string content)
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var response = await client.SendRawAsync(HttpMethod.Post, $"/api/worlds/{world.Id}/articles", $$"""{"title":"x","type":"Lore","content":{{content}}}""");

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("content", await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task OversizedContent_Returns422()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();
        var bigText = new string('x', 210 * 1024);

        var response = await client.SendRawAsync(
            HttpMethod.Post,
            $"/api/worlds/{world.Id}/articles",
            $$$"""{"title":"x","type":"Lore","content":{"type":"doc","content":[{"type":"text","text":"{{{bigText}}}"}]}}""");

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("//evil.example.com/x.jpg")]
    [InlineData("/\\evil.example.com")]
    [InlineData("ftp://example.com/x.jpg")]
    [InlineData("not a url")]
    public async Task UnsafeCoverUrls_Return422(string url)
    {
        var response = await factory.CreateClient(TestUser.Mira).PostJsonAsync("/api/worlds", new { name = "Covers", summary = "", coverImageUrl = url });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("coverImageUrl", await response.ErrorFieldsAsync());
    }

    [Theory]
    [InlineData("/api/worlds/not-a-guid")]
    [InlineData("/api/worlds/b0000000-0000-0000-0000-000000000001/articles/123")]
    [InlineData("/api/nothing-here")]
    public async Task NonGuidIdsAndUnknownRoutes_Return404ProblemDetails(string url)
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync(url);

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RelationshipIdFromAnotherArticle_Returns404()
    {
        var page = await (await factory.CreateClient(TestUser.Guest).GetUrlAsync($"{JuozasRelationships}?direction=outgoing")).ReadJsonAsync();
        var relationshipId = page.GetProperty("items")[0].GetProperty("id").GetGuid();

        // The Reckoning of Years has no relationships at all.
        var response = await factory.CreateClient(TestUser.Guest)
            .GetUrlAsync($"{ValderiaArticles}/{SeedIds.For("valderia/reckoning")}/relationships/{relationshipId}");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ConcurrentDuplicateCreates_OneWinsTheRestGet409()
    {
        var client = factory.CreateClient(TestUser.Mira);
        var world = await client.CreateWorldAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            client.PostJsonAsync($"/api/worlds/{world.Id}/articles", new { title = "Race", type = "Lore" })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }
}
