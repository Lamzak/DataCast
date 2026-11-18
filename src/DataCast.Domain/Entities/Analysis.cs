using DataCast.Domain.Common;
using DataCast.Domain.Enums;

namespace DataCast.Domain.Entities;

public class Analysis : BaseEntity, ICompanyOwned, IUserOwned
{
    public Guid CompanyId { get; set; }

    // Who asked the question; the company owns it.
    public string? UserId { get; set; }

    public Guid DatasetId { get; set; }
    public Dataset Dataset { get; set; } = null!;

    public required string Question { get; set; }
    public MlTaskType TaskType { get; set; }
    public string? TargetColumn { get; set; }
    public AnalysisStatus Status { get; set; } = AnalysisStatus.Queued;

    // Agent plan, metrics and report are stored as jsonb.
    public string? Plan { get; set; }
    public string? Metrics { get; set; }
    public string? Report { get; set; }

    public string? ModelPath { get; set; }
    public string? ErrorMessage { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public List<Prediction> Predictions { get; set; } = [];
}
