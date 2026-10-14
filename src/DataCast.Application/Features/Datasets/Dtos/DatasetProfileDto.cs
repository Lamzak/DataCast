using DataCast.Application.Common.Models;

namespace DataCast.Application.Features.Datasets.Dtos;

public sealed record DatasetProfileDto(
    Guid Id,
    string Name,
    string OriginalFileName,
    long FileSizeBytes,
    DateTime CreatedAt,
    FileFormat Format,
    DatasetProfile Profile);
