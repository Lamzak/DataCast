using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;

namespace DataCast.Application.Common.Interfaces;

// Deterministic ML.NET training; the LLM is never involved here.
public interface IMlEngine
{
    Result<TrainedModel> Train(
        TabularData data,
        FileFormat format,
        DatasetProfile profile,
        AnalysisPlan plan,
        Action<int>? onModelTried = null,
        CancellationToken cancellationToken = default);
}

// The model is an ML.NET .zip, saved through IFileStorage.
public sealed record TrainedModel(TrainingResult Result, byte[] ModelZip);
