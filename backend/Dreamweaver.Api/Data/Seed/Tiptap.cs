using System.Text.Json.Nodes;

namespace Dreamweaver.Api.Data.Seed;

/// <summary>Small helpers for writing Tiptap documents in the seed data.</summary>
internal static class Tiptap
{
    public static string Doc(params JsonObject[] blocks) =>
        new JsonObject { ["type"] = "doc", ["content"] = new JsonArray(blocks) }.ToJsonString();

    public static JsonObject H(string text, int level = 2) => new()
    {
        ["type"] = "heading",
        ["attrs"] = new JsonObject { ["level"] = level },
        ["content"] = Inline(text),
    };

    /// <summary>A paragraph. Text wrapped in **double stars** becomes bold.</summary>
    public static JsonObject P(string text) => new() { ["type"] = "paragraph", ["content"] = Inline(text) };

    public static JsonObject List(params string[] items) => new()
    {
        ["type"] = "bulletList",
        ["content"] = new JsonArray(items.Select(item => (JsonNode)new JsonObject
        {
            ["type"] = "listItem",
            ["content"] = new JsonArray(P(item)),
        }).ToArray()),
    };

    public static JsonObject Quote(string text) => new()
    {
        ["type"] = "blockquote",
        ["content"] = new JsonArray(P(text)),
    };

    private static JsonArray Inline(string text)
    {
        var nodes = new JsonArray();
        var parts = text.Split("**");
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0)
            {
                continue;
            }

            var node = new JsonObject { ["type"] = "text", ["text"] = parts[i] };
            if (i % 2 == 1)
            {
                node["marks"] = new JsonArray(new JsonObject { ["type"] = "bold" });
            }

            nodes.Add(node);
        }

        return nodes;
    }
}
