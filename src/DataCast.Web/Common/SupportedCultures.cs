using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace DataCast.Web.Common;

public static class SupportedCultures
{
    public const string Default = "sq";

    public static readonly string[] All = ["sq", "en"];

    // The language the page is shown in, as stored on accounts.
    public static string Current => Supported(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    public static string Supported(string? language) =>
        language is not null && All.Contains(language) ? language : Default;

    // Blazor Server reads the culture once per circuit, from this cookie.
    public static void SetCookie(HttpContext context, string culture) =>
        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
}
