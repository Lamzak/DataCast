namespace DataCast.Application.Features.Datasets.Dtos;

public sealed record DatasetListItemDto(
    Guid Id,
    string Name,
    string OriginalFileName,
    int RowCount,
    int ColumnCount,
    double? QualityScore,
    DateTime CreatedAt);
