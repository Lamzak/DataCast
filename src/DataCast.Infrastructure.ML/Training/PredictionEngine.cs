using System.Globalization;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace DataCast.Infrastructure.ML.Training;

// Loads a saved AutoML model and scores new rows built the same way as the training rows.
internal sealed class PredictionEngine(ILogger<PredictionEngine> logger) : IPredictionEngine
{
    public Result<IReadOnlyList<RowPrediction>> Predict(
        TabularData data,
        FileFormat format,
        DatasetProfile newProfile,
        DatasetProfile trainingProfile,
        AnalysisPlan plan,
        TrainingResult result,
        Stream model)
    {
        try
        {
            var ml = new MLContext();
            var transformer = ml.Model.Load(model, out _);

            var table = TrainingTable.ForPrediction(data, format, trainingProfile, newProfile, plan);
            var loader = ml.Data.CreateTextLoader(table.LoaderColumns(), separatorChar: '\t', hasHeader: true);
            var scored = transformer.Transform(loader.Load(new InMemoryTextSource(table.ToTsv(data.Rows))));

            return plan.TaskType switch
            {
                MlTaskType.BinaryClassification => Binary(scored, result, trainingProfile, plan),
                MlTaskType.MulticlassClassification => scored.GetColumn<ReadOnlyMemory<char>>("PredictedLabel")
                    .Select(label => new RowPrediction(label.ToString(), null)).ToList(),
                _ => scored.GetColumn<float>("Score")
                    .Select(score => new RowPrediction(Math.Round(score, 4).ToString(CultureInfo.InvariantCulture), null)).ToList()
            };
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException)
        {
            logger.LogWarning(ex, "Prediction failed");
            return AnalysisErrors.TrainingFailed;
        }
    }

    // Maps true/false back to the original class names, e.g. Churn = Yes / No.
    private static List<RowPrediction> Binary(IDataView scored, TrainingResult result, DatasetProfile trainingProfile, AnalysisPlan plan)
    {
        var labels = scored.GetColumn<bool>("PredictedLabel").ToList();
        var probabilities = scored.Schema.GetColumnOrNull("Probability") is not null
            ? scored.GetColumn<float>("Probability").Select(p => (double?)Math.Round(p, 4)).ToList()
            : labels.Select(_ => (double?)null).ToList();

        // Older results did not store the "no" class; the training profile's top values still know it.
        var positive = result.PositiveClass ?? "true";
        var negative = result.NegativeClass
                       ?? trainingProfile.Columns.FirstOrDefault(c => c.Name == plan.TargetColumn)?.TopValues?
                           .Select(v => v.Value).FirstOrDefault(v => v != positive)
                       ?? "false";
        return labels.Select((label, i) => new RowPrediction(label ? positive : negative, probabilities[i])).ToList();
    }
}
