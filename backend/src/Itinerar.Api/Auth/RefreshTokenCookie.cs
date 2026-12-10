namespace Itinerar.Api.Auth;

/// <summary>
/// Cookie-ul cu refresh token-ul clientului web: inaccesibil scripturilor, doar prin HTTPS,
/// doar către aceeași origine și doar pe rutele /auth (design.md, decizia 6).
/// </summary>
public static class RefreshTokenCookie
{
    public const string Name = "itinerar_rt";
    public const string Path = "/auth";

    public static void Write(HttpResponse response, string refreshToken, DateTimeOffset expiresAt) =>
        response.Cookies.Append(Name, refreshToken, Options(expiresAt));

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, Options(expiresAt: null));

    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(Name, out var value) && !string.IsNullOrEmpty(value) ? value : null;

    private static CookieOptions Options(DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt,
        IsEssential = true,
    };
}
