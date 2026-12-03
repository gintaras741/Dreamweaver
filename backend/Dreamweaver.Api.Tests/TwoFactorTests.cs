using System.Net;
using Dreamweaver.Api.Features.Auth;
using Dreamweaver.Api.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Dreamweaver.Api.Tests;

public sealed class TwoFactorTests(ApiFactory factory)
{
    [Fact]
    public async Task FullFlow_SetupEnableLoginWithCodeAndRecoveryCode_ThenDisable()
    {
        var user = await factory.RegisterAsync();
        var client = factory.CreateClient(user);

        // Off by default.
        var status = await (await client.GetUrlAsync("/api/auth/2fa")).ReadAsync<TwoFactorStatusDto>();
        Assert.False(status.Enabled);

        // Setup gives a key and an otpauth:// URI for the QR code.
        var setup = await (await client.PostJsonAsync("/api/auth/2fa/setup", new { })).ReadAsync<TwoFactorSetupDto>();
        Assert.StartsWith("otpauth://totp/Dreamweaver%3A", setup.OtpauthUri, StringComparison.Ordinal);
        Assert.Contains("issuer=Dreamweaver", setup.OtpauthUri, StringComparison.Ordinal);

        // A wrong first code doesn't enable anything.
        await (await client.PostJsonAsync("/api/auth/2fa/enable", new { code = "000000" })).ShouldBe(HttpStatusCode.UnprocessableEntity);

        var enable = await client.PostJsonAsync("/api/auth/2fa/enable", new { code = Totp.Code(setup.SharedKey) });
        await enable.ShouldBe(HttpStatusCode.OK);
        var recoveryCodes = (await enable.ReadAsync<RecoveryCodesDto>()).RecoveryCodes;
        Assert.Equal(10, recoveryCodes.Count);

        // Password alone is no longer enough: no tokens, no cookie, just a challenge.
        var login = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password });
        await login.ShouldBe(HttpStatusCode.OK);
        var challenge = await login.ReadAsync<LoginResponse>();
        Assert.True(challenge.RequiresTwoFactor);
        Assert.Null(challenge.AccessToken);
        Assert.Null(login.RefreshCookieValue());

        var verify = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/2fa/verify", new
        {
            challengeToken = challenge.ChallengeToken,
            code = Totp.Code(setup.SharedKey),
        });
        await verify.ShouldBe(HttpStatusCode.OK);
        Assert.NotNull(verify.RefreshCookieValue());
        var session = await verify.ReadAsync<AuthResponse>();

        // The challenge can't be used twice.
        await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/2fa/verify", new
        {
            challengeToken = challenge.ChallengeToken,
            code = Totp.Code(setup.SharedKey),
        })).ShouldBe(HttpStatusCode.Unauthorized);

        // A recovery code works once.
        var second = await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password }))
            .ReadAsync<LoginResponse>();
        await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/2fa/verify", new
        {
            challengeToken = second.ChallengeToken,
            recoveryCode = $"  {recoveryCodes[0].ToLowerInvariant()} ",
        })).ShouldBe(HttpStatusCode.OK);

        var third = await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password }))
            .ReadAsync<LoginResponse>();
        await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/2fa/verify", new
        {
            challengeToken = third.ChallengeToken,
            recoveryCode = recoveryCodes[0],
        })).ShouldBe(HttpStatusCode.Unauthorized);

        var signedIn = factory.CreateAnonymousClient().WithToken(session.AccessToken);
        Assert.Equal(9, (await (await signedIn.GetUrlAsync("/api/auth/2fa")).ReadAsync<TwoFactorStatusDto>()).RecoveryCodesLeft);

        // Turning it off needs a valid code too.
        await (await signedIn.PostJsonAsync("/api/auth/2fa/disable", new { code = "111111" })).ShouldBe(HttpStatusCode.UnprocessableEntity);
        await (await signedIn.PostJsonAsync("/api/auth/2fa/disable", new { code = Totp.Code(setup.SharedKey) })).ShouldBe(HttpStatusCode.NoContent);

        var plainLogin = await factory.LoginAsync(user.Email, user.Password);
        Assert.False(string.IsNullOrEmpty(plainLogin.AccessToken));
    }

    [Fact]
    public async Task ChallengeToken_IsNotAnAccessToken()
    {
        var (user, _) = await RegisterWithTwoFactorAsync();
        var challenge = await (await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password }))
            .ReadAsync<LoginResponse>();

        var response = await factory.CreateAnonymousClient().WithToken(challenge.ChallengeToken!).GetUrlAsync("/api/auth/me");

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccessToken_IsNotAChallengeToken()
    {
        var (user, key) = await RegisterWithTwoFactorAsync();

        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/2fa/verify", new
        {
            challengeToken = user.AccessToken,
            code = Totp.Code(key),
        });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task WrongCodes_CountTowardsTheLockout()
    {
        var (user, key) = await RegisterWithTwoFactorAsync();
        var anonymous = factory.CreateAnonymousClient();
        var challenge = await (await anonymous.PostJsonAsync("/api/auth/login", new { email = user.Email, password = user.Password }))
            .ReadAsync<LoginResponse>();

        for (var i = 0; i < 5; i++)
        {
            await (await anonymous.PostJsonAsync("/api/auth/2fa/verify", new { challengeToken = challenge.ChallengeToken, code = "000000" }))
                .ShouldBe(HttpStatusCode.Unauthorized);
        }

        var response = await anonymous.PostJsonAsync("/api/auth/2fa/verify", new { challengeToken = challenge.ChallengeToken, code = Totp.Code(key) });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
        Assert.Contains("Too many failed attempts", (await response.ReadJsonAsync()).GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"challengeToken":"x"}""")]
    [InlineData("""{"challengeToken":"x","code":"123456","recoveryCode":"ABCDE-12345"}""")]
    [InlineData("""{"code":"123456"}""")]
    public async Task Verify_BadBodies_Return422(string body)
    {
        var response = await factory.CreateAnonymousClient().SendRawAsync(HttpMethod.Post, "/api/auth/2fa/verify", body);

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Verify_GarbageChallenge_Returns401()
    {
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/2fa/verify", new { challengeToken = "garbage", code = "123456" });

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Setup_WhenAlreadyEnabled_Returns409()
    {
        var (user, _) = await RegisterWithTwoFactorAsync();

        var response = await factory.CreateClient(user).PostJsonAsync("/api/auth/2fa/setup", new { });

        await response.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Enable_WithoutSetup_Returns422()
    {
        var user = await factory.RegisterAsync();

        var response = await factory.CreateClient(user).PostJsonAsync("/api/auth/2fa/enable", new { code = "123456" });

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Endpoints_RequireSignIn()
    {
        var guest = factory.CreateClient(TestUser.Guest);

        await (await guest.GetUrlAsync("/api/auth/2fa")).ShouldBe(HttpStatusCode.Unauthorized);
        await (await guest.PostJsonAsync("/api/auth/2fa/setup", new { })).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RecoveryCodes_AreStoredHashed()
    {
        var user = await factory.RegisterAsync();
        var client = factory.CreateClient(user);
        var setup = await (await client.PostJsonAsync("/api/auth/2fa/setup", new { })).ReadAsync<TwoFactorSetupDto>();
        var codes = await (await client.PostJsonAsync("/api/auth/2fa/enable", new { code = Totp.Code(setup.SharedKey) })).ReadAsync<RecoveryCodesDto>();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
        var stored = db.Set<Microsoft.AspNetCore.Identity.IdentityUserToken<Guid>>()
            .Single(t => t.UserId == user.UserId && t.Name == "RecoveryCodes").Value ?? "";

        Assert.Equal(10, stored.Split(';').Length);
        Assert.All(codes.RecoveryCodes, code => Assert.DoesNotContain(code, stored, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SeededAdmin_HasTwoFactorOff()
    {
        var status = await (await factory.CreateClient(TestUser.Admin).GetUrlAsync("/api/auth/2fa")).ReadAsync<TwoFactorStatusDto>();

        Assert.False(status.Enabled);
    }

    private async Task<(TestSession User, string Key)> RegisterWithTwoFactorAsync()
    {
        var user = await factory.RegisterAsync();
        var client = factory.CreateClient(user);
        var setup = await (await client.PostJsonAsync("/api/auth/2fa/setup", new { })).ReadAsync<TwoFactorSetupDto>();
        await (await client.PostJsonAsync("/api/auth/2fa/enable", new { code = Totp.Code(setup.SharedKey) })).ShouldBe(HttpStatusCode.OK);
        return (user, setup.SharedKey);
    }
}
