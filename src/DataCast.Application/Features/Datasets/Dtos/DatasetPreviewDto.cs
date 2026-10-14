using DataCast.Application.Common.Models;

namespace DataCast.Application.Features.Datasets.Dtos;

public sealed record DatasetPreviewDto(
    string FileKey,
    string FileName,
    FileFormat Format,
    IReadOnlyList<string> SheetNames,
    TabularData Preview);
