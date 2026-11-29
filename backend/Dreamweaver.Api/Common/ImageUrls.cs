namespace Dreamweaver.Api.Common;

/// <summary>
/// All assumptions about image URLs live here. Today images are plain URLs; when uploads
/// arrive this is where an IFileStorage-backed URL scheme gets added.
/// </summary>
public static class ImageUrls
{
    public const int MaxLength = 2048;

    /// <summary>Allows http(s) URLs and site-relative paths. Blocks javascript:, data: and protocol-relative URLs.</summary>
    public static bool IsAllowed(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return true;
        }

        if (url.StartsWith('/'))
        {
            // "//host" and "/\host" are treated by browsers as links to another site.
            return !url.StartsWith("//", StringComparison.Ordinal) && !url.Contains('\\', StringComparison.Ordinal);
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
