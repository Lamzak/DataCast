namespace DataCast.Domain.Enums;

public enum AnalysisStatus
{
    Queued = 0,
    Profiling = 1,
    Training = 2,
    Explaining = 3,
    Completed = 4,
    Failed = 5
}
