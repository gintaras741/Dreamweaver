using System.Net;
using Dreamweaver.Api.Features.Auth;
using Dreamweaver.Api.Features.Users;
using Dreamweaver.Api.Tests.Infrastructure;

namespace Dreamweaver.Api.Tests;

public sealed class AuthTests(ApiFactory factory)
{
    [Fact]
    public async Task Register_SignsInAndSetsSecureRefreshCookie()
    {
        var email = $"New.User-{Guid.NewGuid():N}@Example.com";

        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/register", new
        {
            email,
            password = "longer pass 1",
            displayName = "  Rūta ",
        });

        await response.ShouldBe(HttpStatusCode.Created);
        Assert.Equal("/api/auth/me", response.Headers.Location?.AbsolutePath);
        var body = await response.ReadAsync<AuthResponse>();
        Assert.Equal(email.ToLowerInvariant(), body.User.Email);
        Assert.Equal("Rūta", body.User.DisplayName);
        Assert.Equal(UserRole.Member, body.User.Role);
        Assert.Equal(15 * 60, body.ExpiresIn);

        var cookie = response.RefreshSetCookieHeader()?.ToUpperInvariant();
        Assert.NotNull(cookie);
        Assert.Contains("HTTPONLY", cookie, StringComparison.Ordinal);
        Assert.Contains("SECURE", cookie, StringComparison.Ordinal);
        Assert.Contains("SAMESITE=STRICT", cookie, StringComparison.Ordinal);
        Assert.Contains("PATH=/API/AUTH", cookie, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Register_ExistingEmailIgnoringCase_Returns409()
    {
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/register", new
        {
            email = "MIRA@dreamweaver.dev",
            password = "longer pass 1",
            displayName = "Copycat",
        });

        await response.ShouldBe(HttpStatusCode.Conflict);
        Assert.Contains("email", await response.ErrorFieldsAsync());
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("1234567890")]
    public async Task Register_WeakPassword_Returns422(string password)
    {
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/register", new
        {
            email = $"weak-{Guid.NewGuid():N}@example.com",
            password,
            displayName = "Weak",
        });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("password", await response.ErrorFieldsAsync());
    }

    [Fact]
    public async Task Register_InvalidEmailAndName_Returns422()
    {
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/register", new
        {
            email = "not-an-email",
            password = "longer pass 1",
            displayName = "x",
        });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var fields = await response.ErrorFieldsAsync();
        Assert.Contains("email", fields);
        Assert.Contains("displayName", fields);
    }

    [Theory]
    [InlineData(TestUser.Admin, "Admin")]
    [InlineData(TestUser.Mira, "Member")]
    public async Task Login_AccessTokenCarriesTheRole(TestUser user, string role)
    {
        var (email, password) = ApiFactory.Accounts[user];

        var session = await factory.LoginAsync(email, password);

        var jwt = AuthHelpers.Decode(session.AccessToken);
        Assert.Equal("HS256", jwt.Alg);
        Assert.Equal(role, jwt.GetClaim("role").Value);
        Assert.Equal(session.UserId.ToString(), jwt.Subject);
        Assert.Equal(email, jwt.GetClaim("email").Value);
        Assert.False(string.IsNullOrEmpty(jwt.GetClaim("name").Value));
        Assert.False(string.IsNullOrEmpty(jwt.Id));
        Assert.Equal(ApiFactory.JwtIssuer, jwt.Issuer);
        Assert.Contains(ApiFactory.JwtAudience, jwt.Audiences);
        Assert.True(jwt.TryGetPayloadValue<long>("iat", out _));
        Assert.Equal(TimeSpan.FromMinutes(15), jwt.ValidTo - jwt.IssuedAt);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401WithoutCookie()
    {
        var user = await factory.RegisterAsync();

        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = user.Email, password = "wrong pass 1" });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
        Assert.Null(response.RefreshCookieValue());
    }

    [Fact]
    public async Task Login_UnknownEmail_Returns401()
    {
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = "nobody@dreamweaver.dev", password = "Mira12345" });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_ManyAtOnceForTheSameUser_AllSucceed()
    {
        var user = await factory.RegisterAsync();
        var client = factory.CreateAnonymousClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            client.PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
    }

    [Fact]
    public async Task Login_FiveFailures_LockTheAccount()
    {
        var session = await factory.RegisterAsync();
        var client = factory.CreateAnonymousClient();

        for (var i = 0; i < 5; i++)
        {
            await (await client.PostJsonAsync("/api/auth/login", new { email = session.Email, password = "wrong pass 9" }))
                .ShouldBe(HttpStatusCode.Unauthorized);
        }

        var response = await client.PostJsonAsync("/api/auth/login", new { email = session.Email, password = session.Password });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
        var body = await response.ReadJsonAsync();
        Assert.Contains("Too many failed attempts", body.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Me_ReturnsTheSignedInUser()
    {
        var response = await factory.CreateClient(TestUser.Tomas).GetUrlAsync("/api/auth/me");

        await response.ShouldBe(HttpStatusCode.OK);
        Assert.Equal("tomas@dreamweaver.dev", (await response.ReadAsync<UserDto>()).Email);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401ProblemDetails()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync("/api/auth/me");

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_RotatesTheRefreshToken()
    {
        var session = await factory.RegisterAsync();

        var response = await factory.PostWithCookieAsync("refresh", session.RefreshToken);

        await response.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadAsync<AuthResponse>();
        var newCookie = response.RefreshCookieValue();
        Assert.NotNull(newCookie);
        Assert.NotEqual(session.RefreshToken, newCookie);
        Assert.NotEqual(session.AccessToken, body.AccessToken);
        await (await factory.CreateAnonymousClient().WithToken(body.AccessToken).GetUrlAsync("/api/auth/me")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ReusingAnOldToken_RevokesTheWholeFamily()
    {
        var session = await factory.RegisterAsync();
        var first = await factory.PostWithCookieAsync("refresh", session.RefreshToken);
        var current = first.RefreshCookieValue();

        // The old token is presented again: someone copied it.
        var reuse = await factory.PostWithCookieAsync("refresh", session.RefreshToken);
        await reuse.ShouldBe(HttpStatusCode.Unauthorized);

        // So the legitimate, newest token from the same login no longer works either.
        var afterReuse = await factory.PostWithCookieAsync("refresh", current);
        await afterReuse.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_DoesNotAffectOtherLogins()
    {
        var session = await factory.RegisterAsync();
        var otherDevice = await factory.LoginAsync(session.Email, session.Password);
        await factory.PostWithCookieAsync("refresh", session.RefreshToken);

        await factory.PostWithCookieAsync("refresh", session.RefreshToken);

        await (await factory.PostWithCookieAsync("refresh", otherDevice.RefreshToken)).ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-real-token")]
    public async Task Refresh_WithoutAValidCookie_Returns401(string? cookie)
    {
        var response = await factory.PostWithCookieAsync("refresh", cookie);

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_RevokesBothTokens()
    {
        var session = await factory.RegisterAsync();

        var response = await factory.PostWithCookieAsync("logout", session.RefreshToken, session.AccessToken);

        await response.ShouldBe(HttpStatusCode.NoContent);
        Assert.Null(response.RefreshCookieValue());
        Assert.NotNull(response.RefreshSetCookieHeader());

        // The access token is denylisted even though it hasn't expired.
        await (await factory.CreateClient(session).GetUrlAsync("/api/auth/me")).ShouldBe(HttpStatusCode.Unauthorized);
        await (await factory.PostWithCookieAsync("refresh", session.RefreshToken)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WithNothing_StillReturns204()
    {
        var response = await factory.PostWithCookieAsync("logout", refreshToken: null);

        await response.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task LogoutAll_EndsEverySession()
    {
        var session = await factory.RegisterAsync();
        var otherDevice = await factory.LoginAsync(session.Email, session.Password);

        var response = await factory.PostWithCookieAsync("logout-all", session.RefreshToken, session.AccessToken);

        await response.ShouldBe(HttpStatusCode.NoContent);
        await (await factory.PostWithCookieAsync("refresh", otherDevice.RefreshToken)).ShouldBe(HttpStatusCode.Unauthorized);
        await (await factory.CreateClient(session).GetUrlAsync("/api/auth/me")).ShouldBe(HttpStatusCode.Unauthorized);

        // The other device's access token still works until it expires (documented trade-off).
        await (await factory.CreateClient(otherDevice).GetUrlAsync("/api/auth/me")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LogoutAll_WithoutToken_Returns401()
    {
        var response = await factory.PostWithCookieAsync("logout-all", refreshToken: null);

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
