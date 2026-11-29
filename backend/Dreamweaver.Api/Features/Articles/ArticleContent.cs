using System.Text;
using System.Text.Json;
using Dreamweaver.Api.Common;

namespace Dreamweaver.Api.Features.Articles;

/// <summary>Rules for the Tiptap document stored in <see cref="Article.Content"/>.</summary>
public static class ArticleContent
{
    public const int MaxBytes = 200 * 1024;
    public const string EmptyDocument = """{"type":"doc","content":[]}""";

    /// <summary>A Tiptap document is a JSON object with "type": "doc" and an optional "content" array.</summary>
    public static bool IsTiptapDocument(JsonElement element) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty("type", out var type)
        && type.ValueKind == JsonValueKind.String
        && type.ValueEquals("doc")
        && (!element.TryGetProperty("content", out var content) || content.ValueKind == JsonValueKind.Array);

    public static bool IsWithinSizeLimit(JsonElement element) =>
        Encoding.UTF8.GetByteCount(element.GetRawText()) <= MaxBytes;

    /// <summary>PostgreSQL jsonb rejects \u0000 and lone surrogates, so check every string in the tree.</summary>
    public static bool HasOnlyStorableText(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return TryGetString(element, out var value) && ValidationRules.IsStorableText(value);
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    if (!HasOnlyStorableText(item))
                    {
                        return false;
                    }
                }

                return true;
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (!ValidationRules.IsStorableText(property.Name) || !HasOnlyStorableText(property.Value))
                    {
                        return false;
                    }
                }

                return true;
            default:
                return true;
        }
    }

    public static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static bool TryGetString(JsonElement element, out string? value)
    {
        try
        {
            value = element.GetString();
            return true;
        }
        catch (InvalidOperationException)
        {
            value = null;
            return false;
        }
    }
}
