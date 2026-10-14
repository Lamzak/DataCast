using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;

namespace DataCast.Application.Common.Interfaces;

// Applies a saved classification or regression model to new rows.
public interface IPredictionEngine
{
    // newProfile describes the new file (its date formats); trainingProfile decides how each column is treated.
    Result<IReadOnlyList<RowPrediction>> Predict(
        TabularData data,
        FileFormat format,
        DatasetProfile newProfile,
        DatasetProfile trainingProfile,
        AnalysisPlan plan,
        TrainingResult result,
        Stream model);
}

// Probability of the "yes" class for binary classification, otherwise null.
public sealed record RowPrediction(string Value, double? Probability);
