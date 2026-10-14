using DataCast.Web.Common;
using Microsoft.AspNetCore.Localization;
using MudBlazor.Services;

namespace DataCast.Web;

public static class DependencyInjection
{
    public static IServiceCollection AddWeb(this IServiceCollection services)
    {
        services.AddRazorComponents()
            .AddInteractiveServerComponents();

        services.AddMudServices();

        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.SetDefaultCulture(SupportedCultures.Default)
                .AddSupportedCultures(SupportedCultures.All)
                .AddSupportedUICultures(SupportedCultures.All);

            // Cookie only, so Albanian stays the default regardless of browser language.
            options.RequestCultureProviders = [new CookieRequestCultureProvider()];
        });

        services.AddScoped<ResultHandler>();
        services.AddScoped<FileDownloader>();

        return services;
    }
}
