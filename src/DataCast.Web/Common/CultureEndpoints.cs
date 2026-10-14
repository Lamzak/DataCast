using Microsoft.AspNetCore.Localization;

namespace DataCast.Web.Common;

public static class CultureEndpoints
{
    // Blazor Server reads the culture once per circuit, so switching sets a cookie and reloads.
    public static IEndpointRouteBuilder MapCultureEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/culture/{culture}", (string culture, string? redirectUri, HttpContext context) =>
        {
            if (!SupportedCultures.All.Contains(culture))
                return Results.BadRequest();

            context.Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax
                });

            return Results.LocalRedirect(IsLocalPath(redirectUri) ? redirectUri! : "/");
        });

        return app;
    }

    private static bool IsLocalPath(string? path) =>
        !string.IsNullOrEmpty(path) && path[0] == '/' && !path.StartsWith("//") && !path.StartsWith("/\\");
}
