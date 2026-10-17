using DataCast.Web.Common;
using DataCast.Web.Reports;
using Microsoft.AspNetCore.Localization;
using MudBlazor.Services;
using QuestPDF.Infrastructure;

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
        services.AddScoped<PlanHandoff>();

        // Free for individuals and companies under 1M USD revenue; see CLAUDE.md before going commercial.
        QuestPDF.Settings.License = LicenseType.Community;
        services.AddScoped<AnalysisPdfReport>();

        return services;
    }
}
