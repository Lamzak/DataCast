using DataCast.Application.Common.Models;

namespace DataCast.Application.Features.Predictions.Dtos;

// Stored as jsonb in Prediction.Summary: counts per predicted class, or the range of predicted amounts.
public sealed record PredictionSummary
{
    public IReadOnlyList<ValueCount> Classes { get; init; } = [];
    public double? Minimum { get; init; }
    public double? Average { get; init; }
    public double? Maximum { get; init; }
}

public sealed record PredictionResultDto(
    Guid Id,
    int RowCount,
    PredictionSummary Summary,
    IReadOnlyList<string> Headers,
    IReadOnlyList<string?[]> PreviewRows);

public sealed record PredictionListItemDto(
    Guid Id,
    Guid AnalysisId,
    string Question,
    string FileName,
    int RowCount,
    DateTime CreatedAt);

public sealed record PredictionFileDto(string FileName, byte[] Content);
