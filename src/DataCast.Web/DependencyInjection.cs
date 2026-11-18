using DataCast.Application.Common.Interfaces;
using DataCast.Web.Common;
using DataCast.Web.Components.Account;
using DataCast.Web.Emails;
using DataCast.Web.Reports;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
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

        AddAuthentication(services);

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

    // Cookie sign-in; the cookie carries the company claims, which the circuit hands to CurrentUser.
    private static void AddAuthentication(IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = AccountRoutes.Login;
            options.AccessDeniedPath = AccountRoutes.Login;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;
        });

        // A removed member loses access at the next check instead of when the cookie expires.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = AccountRoutes.RevalidationInterval);

        services.AddAuthorization();
        services.AddCascadingAuthenticationState();
        services.AddScoped<AuthenticationStateProvider, RevalidatingIdentityStateProvider>();
        services.AddScoped<CircuitHandler, UserCircuitHandler>();
        services.AddScoped<AccountSignIn>();
        services.AddScoped<IAccountEmails, AccountEmails>();
    }
}
