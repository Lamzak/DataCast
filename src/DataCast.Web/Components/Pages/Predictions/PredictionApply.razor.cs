using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Application.Features.Analyses.Queries.GetAnalysis;
using DataCast.Application.Features.Predictions.Commands.Predict;
using DataCast.Application.Features.Predictions.Commands.ScoreDataset;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Application.Features.Predictions.Queries.GetPredictionFile;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Predictions;

public partial class PredictionApply
{
    [Parameter] public Guid Id { get; set; }

    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private FileDownloader Downloader { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private AnalysisDto? _analysis;
    private PredictionResultDto? _result;
    private bool _loaded;
    private bool _busy;
    private bool _scoredOwnData;

    // The prediction and, for yes/no models, the probability come first in the preview.
    private int AddedColumns => HasProbability ? 2 : 1;

    private bool HasProbability => _result?.Headers.Contains(ProbabilityColumn) == true;

    // Only yes/no models have it, and it is always the chance of the "yes" case: "Gjasat që Churn = Yes".
    private string ProbabilityColumn => _analysis?.Result?.PositiveClass is { } positive
        ? L["Predict_ColumnProbabilityOf", _analysis.TargetColumn ?? string.Empty, positive]
        : L["Predict_ColumnProbability"];

    protected override async Task OnParametersSetAsync()
    {
        var result = await Sender.Send(new GetAnalysisQuery(Id));
        _analysis = result.IsSuccess ? result.Value : null;
        _loaded = true;
    }

    private async Task PredictAsync(IBrowserFile file)
    {
        _busy = true;
        try
        {
            // The command validates the size before the stream is read.
            await using var stream = file.OpenReadStream(Math.Max(file.Size, 1));
            var result = await Sender.Send(new PredictCommand(
                Id, file.Name, file.Size, stream, L["Predict_ColumnPrediction"], ProbabilityColumn));
            if (ResultHandler.Handle(result))
                (_result, _scoredOwnData) = (result.Value, false);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task ScoreOwnDataAsync()
    {
        _busy = true;
        try
        {
            var result = await Sender.Send(new ScoreDatasetCommand(Id, L["Predict_ColumnPrediction"], ProbabilityColumn));
            if (ResultHandler.Handle(result))
                (_result, _scoredOwnData) = (result.Value, true);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task DownloadAsync()
    {
        var file = await Sender.Send(new GetPredictionFileQuery(_result!.Id));
        if (ResultHandler.Handle(file))
            await Downloader.DownloadAsync(file.Value);
    }
}
