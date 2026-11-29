using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Relationships;
using Dreamweaver.Api.Features.Worlds;

namespace Dreamweaver.Api.Tests.Infrastructure;

public static class HttpHelpers
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> GetUrlAsync(this HttpClient client, string url) =>
        client.GetAsync(new Uri(url, UriKind.Relative), Ct);

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body, Json, Ct);

    public static Task<HttpResponseMessage> PutJsonAsync(this HttpClient client, string url, object body) =>
        client.PutAsJsonAsync(url, body, Json, Ct);

    public static Task<HttpResponseMessage> DeleteUrlAsync(this HttpClient client, string url) =>
        client.DeleteAsync(new Uri(url, UriKind.Relative), Ct);

    /// <summary>Sends a raw string body, for malformed JSON tests.</summary>
    public static Task<HttpResponseMessage> SendRawAsync(this HttpClient client, HttpMethod method, string url, string? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        return client.SendAsync(request, Ct);
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(Json, Ct) ?? throw new InvalidOperationException("Empty response body.");

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);

    /// <summary>Asserts the status code and that the content type matches it (problem+json for errors).</summary>
    public static async Task ShouldBe(this HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            var body = await response.Content.ReadAsStringAsync(Ct);
            Assert.Fail($"Expected {(int)expected} but got {(int)response.StatusCode}: {body}");
        }

        var contentType = response.Content.Headers.ContentType?.MediaType;
        if (expected == HttpStatusCode.NoContent)
        {
            Assert.Null(contentType);
        }
        else if ((int)expected >= 400)
        {
            Assert.Equal("application/problem+json", contentType);
        }
        else
        {
            Assert.Equal("application/json", contentType);
        }
    }

    /// <summary>The field names in a 422 / 400 response's "errors" object.</summary>
    public static async Task<string[]> ErrorFieldsAsync(this HttpResponseMessage response)
    {
        var json = await response.ReadJsonAsync();
        return json.TryGetProperty("errors", out var errors)
            ? errors.EnumerateObject().Select(p => p.Name).ToArray()
            : [];
    }

    // Small builders for test data.
    public static async Task<WorldDto> CreateWorldAsync(this HttpClient client, string? name = null, WorldVisibility visibility = WorldVisibility.Public)
    {
        var response = await client.PostJsonAsync("/api/worlds", new
        {
            name = name ?? $"Test world {Guid.NewGuid():N}",
            summary = "Created by a test.",
            visibility,
        });
        await response.ShouldBe(HttpStatusCode.Created);
        return await response.ReadAsync<WorldDto>();
    }

    public static async Task<ArticleDto> CreateArticleAsync(this HttpClient client, Guid worldId, string? title = null, ArticleType type = ArticleType.Character)
    {
        var response = await client.PostJsonAsync($"/api/worlds/{worldId}/articles", new
        {
            title = title ?? $"Article {Guid.NewGuid():N}",
            type,
        });
        await response.ShouldBe(HttpStatusCode.Created);
        return await response.ReadAsync<ArticleDto>();
    }

    public static async Task<RelationshipDto> CreateRelationshipAsync(this HttpClient client, Guid worldId, Guid sourceId, Guid targetId, string type = "ally of")
    {
        var response = await client.PostJsonAsync(
            $"/api/worlds/{worldId}/articles/{sourceId}/relationships",
            new { targetArticleId = targetId, type });
        await response.ShouldBe(HttpStatusCode.Created);
        return await response.ReadAsync<RelationshipDto>();
    }
}
