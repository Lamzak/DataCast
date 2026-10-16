using System.Globalization;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Analyses;
using DataCast.Application.Features.Datasets;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;

namespace DataCast.Application.Features.Predictions;

// What scoring needs from a finished analysis: its plan, results, model file and the training data's profile.
public sealed record ScoringModel(
    Guid AnalysisId, Guid DatasetId, string? UserId, AnalysisPlan Plan, TrainingResult Result, string ModelPath, DatasetProfile TrainingProfile);

// Applies a finished analysis' model to rows (an uploaded file or the analysis' own dataset) and saves the scored
// Excel as a Prediction. Shared by PredictCommand and ScoreDatasetCommand.
public sealed class PredictionScorer(
    IBaseRepository<Analysis> analyses,
    IBaseRepository<Prediction> predictions,
    DatasetProfileReader profiles,
    IFileStorage storage,
    IDatasetProfiler profiler,
    IPredictionEngine engine,
    IPredictionWorkbook workbook)
{
    private const string PredictionsFolder = "predictions";
    private const int PreviewRows = 20;

    public async Task<Result<ScoringModel>> LoadAsync(Guid analysisId, CancellationToken cancellationToken)
    {
        var analysis = await analyses.FirstOrDefaultAsync(
            a => a.Id == analysisId,
            a => new { a.DatasetId, a.UserId, a.Status, a.Plan, a.Metrics, a.ModelPath },
            cancellationToken);
        if (analysis is null)
            return AnalysisErrors.NotFound;

        var plan = JsonDefaults.Deserialize<AnalysisPlan>(analysis.Plan);
        var result = JsonDefaults.Deserialize<TrainingResult>(analysis.Metrics);
        if (plan?.TaskType is MlTaskType.Forecasting)
            return PredictionErrors.ForecastNotSupported;
        if (analysis.Status != AnalysisStatus.Completed || plan is null || result is null || analysis.ModelPath is null)
            return PredictionErrors.ModelNotReady;

        var training = await profiles.GetAsync(analysis.DatasetId, cancellationToken);
        if (training.IsFailure)
            return Result<ScoringModel>.Failure(training.Errors);

        return new ScoringModel(analysisId, analysis.DatasetId, analysis.UserId, plan, result, analysis.ModelPath, training.Value.Profile);
    }

    // The added columns are named in the UI language; a previous DataCast result gets them replaced, not duplicated.
    public async Task<Result<PredictionResultDto>> ScoreAsync(
        ScoringModel model,
        TabularData data,
        FileFormat format,
        string fileName,
        string predictionColumn,
        string probabilityColumn,
        CancellationToken cancellationToken)
    {
        if (data.RowCount == 0)
            return DatasetErrors.NoDataRows;

        var missing = model.Plan.FeatureColumns.Where(f => !data.Headers.Contains(f)).ToList();
        if (missing.Count > 0)
            return PredictionErrors.MissingColumns(missing);

        var rows = WithoutColumns(data, [predictionColumn, probabilityColumn], model.Plan.FeatureColumns);
        var newProfile = await Task.Run(() => profiler.Profile(rows, format), cancellationToken);
        await using var modelFile = storage.OpenRead(model.ModelPath);
        var scored = engine.Predict(rows, format, newProfile, model.TrainingProfile, model.Plan, model.Result, modelFile);
        if (scored.IsFailure)
            return Result<PredictionResultDto>.Failure(scored.Errors);

        return await SaveAsync(model, fileName, predictionColumn, probabilityColumn, format, rows, scored.Value, cancellationToken);
    }

    private async Task<Result<PredictionResultDto>> SaveAsync(
        ScoringModel model,
        string fileName,
        string predictionColumn,
        string probabilityColumn,
        FileFormat format,
        TabularData data,
        IReadOnlyList<RowPrediction> scored,
        CancellationToken cancellationToken)
    {
        var hasProbability = scored.Any(s => s.Probability is not null);
        var decimalSeparator = format.FileType == SourceFileType.Csv ? format.DecimalSeparator : ".";
        string Number(double value, string pattern) =>
            value.ToString(pattern, CultureInfo.InvariantCulture).Replace(".", decimalSeparator);

        string?[] Added(RowPrediction p) => hasProbability
            ? [p.Value, p.Probability is { } probability ? Number(probability, "0.####") : null]
            : [p.Value];

        var addedHeaders = hasProbability ? new[] { predictionColumn, probabilityColumn } : [predictionColumn];

        // The file keeps the original columns first; the preview shows the predictions first.
        using var content = new MemoryStream(workbook.Write(data, format, addedHeaders, scored));
        var resultPath = await storage.SaveAsync(content, PredictionsFolder, IPredictionWorkbook.Extension, cancellationToken);

        var summary = Summarize(scored, model.Plan.TaskType);
        var prediction = new Prediction
        {
            UserId = model.UserId,
            AnalysisId = model.AnalysisId,
            FileName = fileName,
            ResultPath = resultPath,
            RowCount = data.RowCount,
            Summary = JsonDefaults.Serialize(summary)
        };
        await predictions.AddAsync(prediction, cancellationToken);

        var preview = data.Rows.Take(PreviewRows).Select((row, i) => Added(scored[i]).Concat(row).ToArray()).ToList();
        return new PredictionResultDto(prediction.Id, data.RowCount, summary, [.. addedHeaders, .. data.Headers], preview);
    }

    // The data without the named columns; columns the model reads are always kept.
    internal static TabularData WithoutColumns(TabularData data, IReadOnlyCollection<string> drop, IReadOnlyCollection<string> keep)
    {
        var kept = data.Headers.Select((name, index) => (name, index))
            .Where(h => keep.Contains(h.name) || !drop.Contains(h.name))
            .Select(h => h.index)
            .ToArray();
        if (kept.Length == data.ColumnCount)
            return data;

        return new TabularData(kept.Select(i => data.Headers[i]).ToList(), data.Rows.Select(r => kept.Select(i => r[i]).ToArray()).ToList())
        {
            Title = data.Title
        };
    }

    private static PredictionSummary Summarize(IReadOnlyList<RowPrediction> scored, MlTaskType task)
    {
        if (task != MlTaskType.Regression)
        {
            return new PredictionSummary
            {
                Classes = scored.GroupBy(s => s.Value)
                    .Select(g => new ValueCount(g.Key, g.Count()))
                    .OrderByDescending(v => v.Count)
                    .ToList()
            };
        }

        var values = scored.Select(s => double.Parse(s.Value, CultureInfo.InvariantCulture)).ToList();
        return new PredictionSummary { Minimum = values.Min(), Average = Math.Round(values.Average(), 4), Maximum = values.Max() };
    }
}
