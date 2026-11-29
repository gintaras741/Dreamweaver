using System.Text;

namespace Dreamweaver.Api.Features.Relationships;

/// <summary>
/// The kind of a relationship ("ruled", "born in"). Any text is allowed for now, normalised to
/// lowercase words separated by single spaces. Kept behind this type so it can later become a
/// RelationshipType entity without touching the rest of the code.
/// </summary>
public readonly record struct RelationshipType
{
    public const int MinLength = 2;
    public const int MaxLength = 64;

    /// <summary>Types the UI offers as suggestions.</summary>
    public static readonly IReadOnlyList<string> Suggested =
    [
        "ruled", "born in", "died in", "located in", "member of", "leader of", "participated in",
        "parent of", "married to", "ally of", "enemy of", "founded", "owns",
    ];

    private RelationshipType(string value) => Value = value;

    public string Value { get; }

    /// <summary>"  Born_In " becomes "born in".</summary>
    public static string Normalize(string raw)
    {
        var builder = new StringBuilder(raw.Length);
        var pendingSpace = false;
        foreach (var c in raw.Trim())
        {
            if (char.IsWhiteSpace(c) || c == '_')
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }

    public static bool IsValid(string? raw) =>
        raw is not null && Normalize(raw).Length is >= MinLength and <= MaxLength;

    public static RelationshipType Create(string raw) =>
        IsValid(raw) ? new RelationshipType(Normalize(raw)) : throw new ArgumentException($"Invalid relationship type '{raw}'.", nameof(raw));

    /// <summary>Values coming back from the database are already normalised.</summary>
    public static RelationshipType FromStorage(string value) => new(value);

    public override string ToString() => Value;
}
