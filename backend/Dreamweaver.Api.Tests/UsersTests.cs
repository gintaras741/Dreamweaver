using System.Net;
using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Users;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

public sealed class UsersTests(ApiFactory factory)
{
    [Fact]
    public async Task List_AsAdmin_ShowsUsersWithPermissionAwareLinks()
    {
        var response = await factory.CreateClient(TestUser.Admin).GetUrlAsync("/api/users?search=dreamweaver.dev&pageSize=100");

        await response.ShouldBe(HttpStatusCode.OK);
        var page = await response.ReadAsync<PagedResponse<UserSummaryDto>>();
        var admin = Assert.Single(page.Items, u => u.Id == SeedIds.Admin);
        var mira = Assert.Single(page.Items, u => u.Id == SeedIds.Mira);
        Assert.Equal(UserRole.Admin, admin.Role);
        Assert.True(mira.WorldCount >= 2);
        Assert.False(admin.Links.ContainsKey("delete"));
        Assert.Equal("DELETE", mira.Links["delete"].Method);
    }

    [Fact]
    public async Task ChangeRole_PromotesAndRevokesTheirSessions()
    {
        var user = await factory.RegisterAsync();

        var response = await factory.CreateClient(TestUser.Admin).PutJsonAsync($"/api/users/{user.UserId}/role", new { role = "Admin" });

        await response.ShouldBe(HttpStatusCode.OK);
        Assert.Equal(UserRole.Admin, (await response.ReadAsync<UserDto>()).Role);
        await (await factory.PostWithCookieAsync("refresh", user.RefreshToken)).ShouldBe(HttpStatusCode.Unauthorized);

        var fresh = await factory.LoginAsync(user.Email, user.Password);
        Assert.Equal("Admin", AuthHelpers.Decode(fresh.AccessToken).GetClaim("role").Value);
    }

    [Fact]
    public async Task ChangeRole_AdminDemotingThemselves_Returns422()
    {
        var response = await factory.CreateClient(TestUser.Admin).PutJsonAsync($"/api/users/{SeedIds.Admin}/role", new { role = "Member" });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("role", await response.ErrorFieldsAsync());
    }

    [Theory]
    [InlineData("""{"role":"Overlord"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{}""", HttpStatusCode.UnprocessableEntity)]
    public async Task ChangeRole_BadBodies(string body, HttpStatusCode expected)
    {
        var user = await factory.RegisterAsync();

        var response = await factory.CreateClient(TestUser.Admin).SendRawAsync(HttpMethod.Put, $"/api/users/{user.UserId}/role", body);

        await response.ShouldBe(expected);
    }

    [Fact]
    public async Task ChangeRole_UnknownUser_Returns404()
    {
        var response = await factory.CreateClient(TestUser.Admin).PutJsonAsync($"/api/users/{Guid.NewGuid()}/role", new { role = "Admin" });

        await response.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangeRole_AsMember_Returns403()
    {
        var user = await factory.RegisterAsync();

        var response = await factory.CreateClient(TestUser.Mira).PutJsonAsync($"/api/users/{user.UserId}/role", new { role = "Admin" });

        await response.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_RemovesTheUserTheirWorldsAndSessions()
    {
        var user = await factory.RegisterAsync();
        var world = await factory.CreateClient(user).CreateWorldAsync();
        var admin = factory.CreateClient(TestUser.Admin);

        await (await admin.DeleteUrlAsync($"/api/users/{user.UserId}")).ShouldBe(HttpStatusCode.NoContent);

        await (await admin.GetUrlAsync($"/api/worlds/{world.Id}")).ShouldBe(HttpStatusCode.NotFound);
        await (await factory.PostWithCookieAsync("refresh", user.RefreshToken)).ShouldBe(HttpStatusCode.Unauthorized);
        await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password }))
            .ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeletedUser_WithAStillValidAccessToken_GetsNoServerError()
    {
        var user = await factory.RegisterAsync();
        await (await factory.CreateClient(TestUser.Admin).DeleteUrlAsync($"/api/users/{user.UserId}")).ShouldBe(HttpStatusCode.NoContent);

        var client = factory.CreateClient(user);

        await (await client.PostJsonAsync("/api/worlds", new { name = "Ghost world", summary = "" })).ShouldBe(HttpStatusCode.Conflict);
        await (await client.GetUrlAsync("/api/auth/me")).ShouldBe(HttpStatusCode.Unauthorized);
        await (await client.GetUrlAsync("/api/me/dashboard")).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Delete_Themselves_Returns422()
    {
        var response = await factory.CreateClient(TestUser.Admin).DeleteUrlAsync($"/api/users/{SeedIds.Admin}");

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Delete_UnknownUser_Returns404()
    {
        var response = await factory.CreateClient(TestUser.Admin).DeleteUrlAsync($"/api/users/{Guid.NewGuid()}");

        await response.ShouldBe(HttpStatusCode.NotFound);
    }
}
