using DataCast.Application.Features.Accounts.Commands.SetLanguage;
using Mediator;

namespace DataCast.Web.Common;

public static class CultureEndpoints
{
    // Blazor Server reads the culture once per circuit, so switching sets a cookie and reloads.
    // A signed-in user's account keeps the choice too, for its emails and for other devices.
    public static IEndpointRouteBuilder MapCultureEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/culture/{culture}", async (string culture, string? redirectUri, HttpContext context, ISender sender) =>
        {
            if (!SupportedCultures.All.Contains(culture))
                return Results.BadRequest();

            SupportedCultures.SetCookie(context, culture);
            await sender.Send(new SetLanguageCommand(culture), context.RequestAborted);

            return Results.LocalRedirect(LocalUrls.IsLocalPath(redirectUri) ? redirectUri! : "/");
        });

        return app;
    }
}
