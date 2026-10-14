using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Application.Features.Predictions.Queries.GetPredictionFile;
using DataCast.Application.Features.Predictions.Queries.GetPredictions;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Predictions;

public partial class PredictionList
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private FileDownloader Downloader { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private List<PredictionListItemDto>? _predictions;

    protected override async Task OnInitializedAsync()
    {
        var result = await Sender.Send(new GetPredictionsQuery());
        _predictions = ResultHandler.Handle(result) ? result.Value : [];
    }

    private async Task DownloadAsync(PredictionListItemDto prediction)
    {
        var file = await Sender.Send(new GetPredictionFileQuery(prediction.Id));
        if (ResultHandler.Handle(file))
            await Downloader.DownloadAsync(file.Value.FileName, file.Value.Content);
    }
}
