using DataCast.Application.Features.Dashboard.Queries.GetDashboard;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages;

public partial class Dashboard
{
    // Upload, ask, predict: the three steps shown before the first upload.
    private static readonly int[] StartSteps = [1, 2, 3];

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private DashboardDto? _dashboard;

    protected override async Task OnInitializedAsync()
    {
        var result = await Sender.Send(new GetDashboardQuery());
        if (ResultHandler.Handle(result))
            _dashboard = result.Value;
    }
}
