using System.Net;
using System.Net.Http.Json;
using Dreamweaver.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace Dreamweaver.Api.Tests;

public sealed class RateLimitTests(ApiFactory factory)
{
    [Fact]
    public async Task Login_TooManyAttempts_Returns429()
    {
        // Same database, but a separate app instance with a limit of 3 per minute.
        await using var limited = factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:AuthPermitLimit", "3"));
        var client = limited.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var ct = TestContext.Current.CancellationToken;
        var body = new { email = "nobody@dreamweaver.dev", password = "wrong pass 1" };

        for (var i = 0; i < 3; i++)
        {
            await (await client.PostAsJsonAsync("/api/auth/login", body, ct)).ShouldBe(HttpStatusCode.Unauthorized);
        }

        var response = await client.PostAsJsonAsync("/api/auth/login", body, ct);

        await response.ShouldBe(HttpStatusCode.TooManyRequests);
        Assert.Equal("60", response.Headers.GetValues("Retry-After").Single());
    }
}
