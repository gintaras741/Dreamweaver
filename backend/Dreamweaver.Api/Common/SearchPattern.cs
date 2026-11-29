namespace Dreamweaver.Api.Common;

/// <summary>Builds ILIKE patterns from user input, escaping the LIKE wildcards.</summary>
public static class SearchPattern
{
    public const string EscapeCharacter = "\\";

    public static string Contains(string term) => $"%{Escape(term.Trim())}%";

    public static string Exact(string term) => Escape(term.Trim());

    private static string Escape(string term) =>
        term.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
