using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Dreamweaver.Api.Features.Auth;
using Features = Dreamweaver.Api.Features;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Dreamweaver.Api.Tests.Infrastructure;

/// <summary>A signed-in throwaway user: access token, raw refresh cookie value and credentials.</summary>
public sealed record TestSession(Guid UserId, string Email, string Password, string AccessToken, string RefreshToken);

public static class AuthHelpers
{
    public const string Password = "pass word 123";

    /// <summary>Registers a brand-new member. Use these for tests that lock, delete or log out users.</summary>
    public static async Task<TestSession> RegisterAsync(this ApiFactory factory, string? displayName = null)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/register", new
        {
            email,
            password = Password,
            displayName = displayName ?? "Test user",
        });
        await response.ShouldBe(HttpStatusCode.Created);
        var body = await response.ReadAsync<AuthResponse>();
        return new TestSession(body.User.Id, email, Password, body.AccessToken, response.RefreshCookieValue() ?? throw new InvalidOperationException("No refresh cookie."));
    }

    public static async Task<TestSession> LoginAsync(this ApiFactory factory, string email, string password)
    {
        var response = await factory.CreateAnonymousClient().PostJsonAsync("/api/auth/login", new { email, password });
        await response.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadAsync<LoginResponse>();
        return new TestSession(body.User!.Id, email, password, body.AccessToken!, response.RefreshCookieValue()!);
    }

    public static HttpClient WithToken(this HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public static HttpClient CreateClient(this ApiFactory factory, TestSession session) =>
        factory.CreateAnonymousClient().WithToken(session.AccessToken);

    /// <summary>Sends POST /api/auth/{action} with the given refresh cookie (and optionally an access token).</summary>
    public static Task<HttpResponseMessage> PostWithCookieAsync(this ApiFactory factory, string action, string? refreshToken, string? accessToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/auth/{action}");
        if (refreshToken is not null)
        {
            request.Headers.Add("Cookie", $"{Features.Auth.RefreshCookie.Name}={refreshToken}");
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return factory.CreateAnonymousClient().SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>The full Set-Cookie header for the refresh cookie, or null.</summary>
    public static string? RefreshSetCookieHeader(this HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(v => v.StartsWith(Features.Auth.RefreshCookie.Name + "=", StringComparison.Ordinal))
            : null;

    /// <summary>The refresh cookie value from Set-Cookie, or null (also null when the cookie is being cleared).</summary>
    public static string? RefreshCookieValue(this HttpResponseMessage response)
    {
        var header = response.RefreshSetCookieHeader();
        if (header is null)
        {
            return null;
        }

        var value = header.Split(';')[0][(Features.Auth.RefreshCookie.Name.Length + 1)..];
        return value.Length == 0 ? null : value;
    }

    public static JsonWebToken Decode(string token) => new(token);
}

/// <summary>Builds deliberately bad tokens for the 401 tests.</summary>
public static class TokenForge
{
    public static string Create(
        Guid userId,
        string role = "Member",
        string secret = ApiFactory.JwtSecret,
        string audience = ApiFactory.JwtAudience,
        DateTime? expires = null,
        string algorithm = SecurityAlgorithms.HmacSha256,
        IDictionary<string, object>? extraClaims = null)
    {
        var now = DateTime.UtcNow;
        var expiresAt = expires ?? now.AddMinutes(15);
        var claims = new Dictionary<string, object>
        {
            ["sub"] = userId.ToString(),
            ["role"] = role,
            ["name"] = "Forged",
            ["jti"] = Guid.NewGuid().ToString("N"),
        };
        foreach (var (key, value) in extraClaims ?? new Dictionary<string, object>())
        {
            claims[key] = value;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.JwtIssuer,
            Audience = audience,
            IssuedAt = expiresAt.AddMinutes(-15),
            NotBefore = expiresAt.AddMinutes(-15),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), algorithm),
            Claims = claims,
        });
    }

    /// <summary>An unsigned token: header {"alg":"none"}, a valid-looking payload and an empty signature.</summary>
    public static string AlgNone(Guid userId)
    {
        static string Part(string json) => Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(json));
        var exp = DateTimeOffset.UtcNow.AddMinutes(15).ToUnixTimeSeconds();
        return Part("""{"alg":"none","typ":"JWT"}""") + "."
            + Part($$"""{"sub":"{{userId}}","role":"Admin","iss":"{{ApiFactory.JwtIssuer}}","aud":"{{ApiFactory.JwtAudience}}","exp":{{exp}},"jti":"x"}""")
            + ".";
    }

    /// <summary>Changes one character in the middle of the signature.</summary>
    public static string Tampered(string token)
    {
        var lastDot = token.LastIndexOf('.');
        var index = lastDot + (token.Length - lastDot) / 2;
        var replacement = token[index] == 'A' ? 'B' : 'A';
        return token[..index] + replacement + token[(index + 1)..];
    }

    /// <summary>Changes the role in the payload without re-signing.</summary>
    public static string WithEditedPayload(string token)
    {
        var parts = token.Split('.');
        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[1])).Replace("\"Member\"", "\"Admin\"", StringComparison.Ordinal);
        return $"{parts[0]}.{Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(payload))}.{parts[2]}";
    }
}
