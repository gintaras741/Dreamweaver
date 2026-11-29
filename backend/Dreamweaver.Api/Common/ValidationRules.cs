using System.Text.RegularExpressions;
using FluentValidation;

namespace Dreamweaver.Api.Common;

/// <summary>Reusable FluentValidation rules.</summary>
public static partial class ValidationRules
{
    /// <summary>
    /// Rejects text PostgreSQL can't store: null bytes and broken UTF-16 (lone surrogates).
    /// Without this, such input would end in a 500 from the database.
    /// </summary>
    public static IRuleBuilderOptions<T, TText> SafeText<T, TText>(this IRuleBuilder<T, TText> rule) =>
        rule.Must(value => IsStorableText(value as string))
            .WithMessage("Contains characters that can't be stored (null bytes or broken unicode).");

    /// <summary>Case-insensitive match against a fixed list. Null means "use the default".</summary>
    public static IRuleBuilderOptions<T, string?> OneOf<T>(this IRuleBuilder<T, string?> rule, IReadOnlyCollection<string> allowed) =>
        rule.Must(value => value is null || allowed.Contains(value, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Must be one of: {string.Join(", ", allowed)}.");

    public static IRuleBuilderOptions<T, string?> ImageUrl<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(ImageUrls.MaxLength)
            .Must(ImageUrls.IsAllowed)
            .WithMessage("Must be an http(s) URL or a path starting with '/'.");

    public static IRuleBuilderOptions<T, string?> HexColor<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is null || HexColorRegex().IsMatch(value))
            .WithMessage("Must be a hex colour like #7A2E2E.");

    /// <summary>EndYear must not be before StartYear (both optional).</summary>
    public static IRuleBuilderOptions<T, int?> NotBefore<T>(this IRuleBuilder<T, int?> rule, Func<T, int?> startYear) =>
        rule.Must((model, end) => end is null || startYear(model) is not { } start || end >= start)
            .WithMessage("End year can't be before the start year.");

    public static bool IsStorableText(string? value)
    {
        if (value is null)
        {
            return true;
        }

        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c == '\0')
            {
                return false;
            }

            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))
                {
                    return false;
                }

                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                return false;
            }
        }

        return true;
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColorRegex();
}
