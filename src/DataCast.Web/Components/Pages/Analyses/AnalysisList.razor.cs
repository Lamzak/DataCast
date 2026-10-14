using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Application.Features.Analyses.Queries.GetAnalyses;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Analyses;

public partial class AnalysisList
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private List<AnalysisListItemDto>? _analyses;

    protected override async Task OnInitializedAsync()
    {
        var result = await Sender.Send(new GetAnalysesQuery());
        _analyses = ResultHandler.Handle(result) ? result.Value : [];
    }

    private void Open(AnalysisListItemDto? analysis)
    {
        if (analysis is not null)
            Navigation.NavigateTo($"analyses/{analysis.Id}");
    }
}
