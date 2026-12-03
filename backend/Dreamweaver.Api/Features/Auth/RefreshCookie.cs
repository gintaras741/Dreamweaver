namespace Dreamweaver.Api.Features.Auth;

/// <summary>
/// The refresh token cookie. HttpOnly (JavaScript can't read it), Secure (HTTPS only),
/// SameSite=Strict (not sent on cross-site requests) and scoped to /api/auth (not sent to any other endpoint).
/// </summary>
public static class RefreshCookie
{
    public const string Name = "dreamweaver_refresh";
    public const string Path = "/api/auth";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, IssuedRefreshToken token) =>
        response.Cookies.Append(Name, token.Token, Options(token.ExpiresAt));

    public static void Clear(HttpResponse response) =>
        response.Cookies.Delete(Name, Options(expires: null));

    private static CookieOptions Options(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
        IsEssential = true,
    };
}
