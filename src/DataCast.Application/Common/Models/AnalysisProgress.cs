using DataCast.Domain.Enums;

namespace DataCast.Application.Common.Models;

public sealed record AnalysisProgress(Guid AnalysisId, AnalysisStatus Status, string? Message = null);
