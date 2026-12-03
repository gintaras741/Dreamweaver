using System.Net;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Tests.Infrastructure;
using Microsoft.IdentityModel.Tokens;

namespace Dreamweaver.Api.Tests;

/// <summary>Every kind of bad token is rejected with 401 on protected endpoints.</summary>
public sealed class TokenValidationTests(ApiFactory factory)
{
    public static TheoryData<string> BadTokens()
    {
        var mira = SeedIds.Mira;
        return new TheoryData<string>
        {
            "garbage",
            "a.b.c",
            TokenForge.Create(mira, expires: DateTime.UtcNow.AddMinutes(-5)),
            TokenForge.Create(mira, secret: "a-completely-different-secret-of-enough-length-000"),
            TokenForge.Create(mira, audience: "someone-else"),
            TokenForge.Create(mira, algorithm: SecurityAlgorithms.HmacSha512),
            TokenForge.Create(mira, extraClaims: new Dictionary<string, object> { ["purpose"] = "2fa" }),
            TokenForge.AlgNone(mira),
            TokenForge.Tampered(TokenForge.Create(mira)),
            TokenForge.WithEditedPayload(TokenForge.Create(mira)),
        };
    }

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task BadTokens_Return401(string token)
    {
        var client = factory.CreateAnonymousClient().WithToken(token);

        await (await client.GetUrlAsync("/api/auth/me")).ShouldBe(HttpStatusCode.Unauthorized);
        await (await client.PostJsonAsync("/api/worlds", new { name = "Forged", summary = "" })).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CorrectlySignedForgedToken_IsAccepted_ShowingTheKeyIsWhatMatters()
    {
        var token = TokenForge.Create(SeedIds.Mira);

        var response = await factory.CreateAnonymousClient().WithToken(token).GetUrlAsync("/api/auth/me");

        await response.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task MemberTokenEditedToAdmin_CannotReachAdminEndpoints()
    {
        var token = TokenForge.WithEditedPayload(TokenForge.Create(SeedIds.Mira));

        var response = await factory.CreateAnonymousClient().WithToken(token).GetUrlAsync("/api/users");

        await response.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnauthorizedResponse_HasWwwAuthenticateHeader()
    {
        var response = await factory.CreateClient(TestUser.Guest).GetUrlAsync("/api/auth/me");

        Assert.Contains(response.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
    }
}
