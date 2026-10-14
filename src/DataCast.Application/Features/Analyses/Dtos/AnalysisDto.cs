using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;

namespace DataCast.Application.Features.Analyses.Dtos;

public sealed record AnalysisDto(
    Guid Id,
    Guid DatasetId,
    string DatasetName,
    string Question,
    MlTaskType TaskType,
    string? TargetColumn,
    AnalysisStatus Status,
    AnalysisPlan? Plan,
    TrainingResult? Result,
    AnalysisReport? Report,
    string? ErrorCode,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt);

public sealed record AnalysisListItemDto(
    Guid Id,
    Guid DatasetId,
    string DatasetName,
    string Question,
    MlTaskType TaskType,
    string? TargetColumn,
    AnalysisStatus Status,
    DateTime CreatedAt);
