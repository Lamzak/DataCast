using DataCast.Application;
using DataCast.Infrastructure;
using DataCast.Infrastructure.AI;
using DataCast.Infrastructure.ML;
using DataCast.Web;
using DataCast.Web.Common;
using DataCast.Web.Components;
using DataCast.Web.Components.Account;
using Hangfire;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddInfrastructureMl(builder.Configuration)
    .AddInfrastructureAi(builder.Configuration)
    .AddWeb();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.Services.ScheduleRecurringJobs();

app.UseSerilogRequestLogging();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapCultureEndpoints();
app.MapAccountEndpoints();

// Local requests only: it lists the jobs of every company, so it is an operator tool, not a customer page.
app.MapHangfireDashboard("/hangfire");

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
