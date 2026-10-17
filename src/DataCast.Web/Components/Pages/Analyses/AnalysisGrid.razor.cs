using DataCast.Application.Common.Models;
using DataCast.Application.Common.Paging;
using DataCast.Application.Features.Analyses.Commands.DeleteAnalysis;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Application.Features.Analyses.Queries.GetAnalyses;
using DataCast.Web.Common;
using DataCast.Web.Components.Shared;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Pages.Analyses;

public partial class AnalysisGrid
{
    [Parameter, EditorRequired] public AnalysisSection Section { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;

    private ServerGrid<AnalysisListItemDto> _grid = null!;
    private IReadOnlyList<GridFilter> _filters = [];

    private bool IsPredict => Section == AnalysisSection.Predict;

    private string EmptyIcon => IsPredict ? Icons.Material.Outlined.AutoGraph : Icons.Material.Outlined.Insights;

    protected override void OnInitialized() =>
        _filters =
        [
            new(AnalysisColumns.Status, L["Analysis_Status"], value => L[$"Status_{value}"]),
            .. IsPredict ? [new GridFilter(AnalysisColumns.TaskType, L["Analysis_TaskType"], value => L[$"TaskType_{value}"])] : Array.Empty<GridFilter>(),
            new(AnalysisColumns.Dataset, L["Analysis_Dataset"])
        ];

    private async Task<PagedResult<AnalysisListItemDto>?> LoadAsync(PageRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new GetAnalysesQuery(request, Section), cancellationToken);
        return ResultHandler.Handle(result) ? result.Value : null;
    }

    private async Task DeleteAsync(AnalysisListItemDto analysis)
    {
        if (!await DialogService.ConfirmDeleteAsync(L, "Analysis_DeleteTitle", "Analysis_DeleteMessage"))
            return;

        if (ResultHandler.Handle(await Sender.Send(new DeleteAnalysisCommand(analysis.Id))))
            await _grid.RefreshAsync();
    }

    private void Open(AnalysisListItemDto analysis) => Navigation.NavigateTo(SectionRoutes.Details(analysis.Id, analysis.TaskType));
}
