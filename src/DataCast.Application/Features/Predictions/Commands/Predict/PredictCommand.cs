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
using Mediator;

namespace DataCast.Application.Features.Predictions.Commands.Predict;

// Scores a new file with a finished analysis' model. Column names for the added columns come from the UI language.
public sealed record PredictCommand(
    Guid AnalysisId,
    string FileName,
    long FileSize,
    Stream Content,
    string PredictionColumn,
    string ProbabilityColumn) : ICommand<Result<PredictionResultDto>>;

public sealed class PredictCommandHandler(
    IBaseRepository<Analysis> analyses,
    IBaseRepository<Prediction> predictions,
    DatasetProfileReader profiles,
    IFileStorage storage,
    ITabularFileReader reader,
    IDatasetProfiler profiler,
    IPredictionEngine engine,
    IPredictionWorkbook workbook)
    : ICommandHandler<PredictCommand, Result<PredictionResultDto>>
{
    private const string PredictionsFolder = "predictions";
    private const int PreviewRows = 20;

    public async ValueTask<Result<PredictionResultDto>> Handle(PredictCommand command, CancellationToken cancellationToken)
    {
        var analysis = await analyses.FirstOrDefaultAsync(
            a => a.Id == command.AnalysisId,
            a => new { a.DatasetId, a.UserId, a.Status, a.Plan, a.Metrics, a.ModelPath },
            cancellationToken);
        if (analysis is null)
            return AnalysisErrors.NotFound;

        var plan = JsonDefaults.Deserialize<AnalysisPlan>(analysis.Plan);
        var result = JsonDefaults.Deserialize<TrainingResult>(analysis.Metrics);
        if (analysis.Status != AnalysisStatus.Completed || plan is null || result is null || analysis.ModelPath is null)
            return PredictionErrors.ModelNotReady;
        if (plan.TaskType == MlTaskType.Forecasting)
            return PredictionErrors.ForecastNotSupported;

        var training = await profiles.GetAsync(analysis.DatasetId, cancellationToken);
        if (training.IsFailure)
            return Result<PredictionResultDto>.Failure(training.Errors);

        var key = await storage.SaveAsync(command.Content, DatasetFileRules.StagingFolder,
            Path.GetExtension(command.FileName).ToLowerInvariant(), cancellationToken);
        try
        {
            var inspection = await reader.InspectAsync(key, cancellationToken);
            if (inspection.IsFailure)
                return Result<PredictionResultDto>.Failure(inspection.Errors);

            var format = inspection.Value.Format;
            var data = await reader.ReadAsync(key, format, cancellationToken: cancellationToken);
            if (data.IsFailure)
                return Result<PredictionResultDto>.Failure(data.Errors);
            if (data.Value.RowCount == 0)
                return DatasetErrors.NoDataRows;

            var missing = plan.FeatureColumns.Where(f => !data.Value.Headers.Contains(f)).ToList();
            if (missing.Count > 0)
                return PredictionErrors.MissingColumns(missing);

            // A previous DataCast result uploaded again gets its prediction columns replaced, not duplicated.
            var rows = WithoutColumns(data.Value, [command.PredictionColumn, command.ProbabilityColumn], plan.FeatureColumns);

            var newProfile = await Task.Run(() => profiler.Profile(rows, format), cancellationToken);
            await using var model = storage.OpenRead(analysis.ModelPath);
            var scored = engine.Predict(rows, format, newProfile, training.Value.Profile, plan, result, model);
            if (scored.IsFailure)
                return Result<PredictionResultDto>.Failure(scored.Errors);

            return await SaveAsync(command, analysis.UserId, format, rows, scored.Value, plan.TaskType, cancellationToken);
        }
        finally
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
    }

    private async Task<Result<PredictionResultDto>> SaveAsync(
        PredictCommand command,
        string? userId,
        FileFormat format,
        TabularData data,
        IReadOnlyList<RowPrediction> scored,
        MlTaskType task,
        CancellationToken cancellationToken)
    {
        var hasProbability = scored.Any(s => s.Probability is not null);
        var decimalSeparator = format.FileType == SourceFileType.Csv ? format.DecimalSeparator : ".";
        string Number(double value, string pattern) =>
            value.ToString(pattern, CultureInfo.InvariantCulture).Replace(".", decimalSeparator);

        string?[] Added(RowPrediction p) => hasProbability
            ? [p.Value, p.Probability is { } probability ? Number(probability, "0.####") : null]
            : [p.Value];

        var addedHeaders = hasProbability ? new[] { command.PredictionColumn, command.ProbabilityColumn } : [command.PredictionColumn];

        // The file keeps the original columns first; the preview shows the predictions first.
        using var content = new MemoryStream(workbook.Write(data, format, addedHeaders, scored));
        var resultPath = await storage.SaveAsync(content, PredictionsFolder, IPredictionWorkbook.Extension, cancellationToken);

        var summary = Summarize(scored, task);
        var prediction = new Prediction
        {
            UserId = userId,
            AnalysisId = command.AnalysisId,
            FileName = command.FileName,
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
