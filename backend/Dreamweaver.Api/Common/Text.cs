namespace Dreamweaver.Api.Common;

public static class Text
{
    /// <summary>Trims the value and turns blank strings into null.</summary>
    public static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
