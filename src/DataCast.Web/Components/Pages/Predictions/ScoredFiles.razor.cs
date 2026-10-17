using DataCast.Application.Common.Paging;
using DataCast.Application.Features.Predictions.Commands.DeletePrediction;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Application.Features.Predictions.Queries.GetPredictionFile;
using DataCast.Application.Features.Predictions.Queries.GetPredictions;
using DataCast.Web.Common;
using DataCast.Web.Components.Shared;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Pages.Predictions;

public partial class PredictionList
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private FileDownloader Downloader { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;

    private ServerGrid<PredictionListItemDto> _grid = null!;

    private IReadOnlyList<GridFilter> _filters = [];

    protected override void OnInitialized() =>
        _filters = [new(PredictionColumns.Analysis, L["Predictions_Analysis"])];

    private async Task<PagedResult<PredictionListItemDto>?> LoadAsync(PageRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new GetPredictionsQuery(request), cancellationToken);
        return ResultHandler.Handle(result) ? result.Value : null;
    }

    private async Task DownloadAsync(PredictionListItemDto prediction)
    {
        var file = await Sender.Send(new GetPredictionFileQuery(prediction.Id));
        if (ResultHandler.Handle(file))
            await Downloader.DownloadAsync(file.Value);
    }

    private async Task DeleteAsync(PredictionListItemDto prediction)
    {
        if (!await DialogService.ConfirmDeleteAsync(L, "Prediction_DeleteTitle", "Prediction_DeleteMessage"))
            return;

        if (ResultHandler.Handle(await Sender.Send(new DeletePredictionCommand(prediction.Id))))
            await _grid.RefreshAsync();
    }
}
