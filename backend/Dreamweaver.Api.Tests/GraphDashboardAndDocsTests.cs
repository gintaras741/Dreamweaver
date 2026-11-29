using System.Net;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Dashboard;
using Dreamweaver.Api.Features.Graph;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

public sealed class GraphDashboardAndDocsTests(ApiFactory factory)
{
    [Fact]
    public async Task Graph_ReturnsAllArticlesAndRelationships()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync($"/api/worlds/{SeedIds.Valderia}/graph");

        await response.ShouldBe(HttpStatusCode.OK);
        var graph = await response.ReadAsync<GraphDto>();
        var nodeIds = graph.Nodes.Select(n => n.Id).ToHashSet();
        Assert.True(graph.Nodes.Count >= 18);
        Assert.True(graph.Edges.Count >= 30);
        Assert.All(graph.Edges, e => Assert.True(nodeIds.Contains(e.Source) && nodeIds.Contains(e.Target)));
        Assert.Contains(graph.Edges, e => e.Source == SeedIds.JuozasII && e.Target == SeedIds.KingdomOfValderia && e.Type == "ruled");
    }

    [Fact]
    public async Task Graph_OfPrivateWorld_IsHiddenFromOthers()
    {
        var response = await factory.CreateClient(TestUser.Mira).GetUrlAsync($"/api/worlds/{SeedIds.Thornbury}/graph");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Dashboard_AggregatesUserWorldsAndArticles()
    {
        var response = await factory.CreateClient(TestUser.Mira).GetUrlAsync("/api/me/dashboard");

        await response.ShouldBe(HttpStatusCode.OK);
        var dashboard = await response.ReadAsync<DashboardDto>();
        Assert.Equal("mira@dreamweaver.dev", dashboard.User.Email);
        Assert.Contains(dashboard.Worlds, w => w.Id == SeedIds.Valderia && w.ArticleCount >= 18);
        Assert.Contains(dashboard.Worlds, w => w.Id == SeedIds.DrownedArchive);
        Assert.InRange(dashboard.RecentArticles.Count, 1, 5);
        Assert.Equal(dashboard.Worlds.Count, dashboard.Totals.Worlds);
        Assert.Equal(dashboard.Worlds.Sum(w => w.ArticleCount), dashboard.Totals.Articles);
    }

    [Fact]
    public async Task Dashboard_AsGuest_Returns401()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync("/api/me/dashboard");

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task OpenApiDocument_AndDocsUi_AreServed()
    {
        var client = factory.CreateClient(TestUser.Guest);

        var spec = await client.GetUrlAsync("/api/openapi/v1.json");
        var docs = await client.GetUrlAsync("/api/docs/");

        Assert.Equal(HttpStatusCode.OK, spec.StatusCode);
        Assert.Equal(HttpStatusCode.OK, docs.StatusCode);
    }

    [Fact]
    public async Task Health_ReportsHealthy()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
