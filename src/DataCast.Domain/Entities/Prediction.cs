using DataCast.Domain.Common;

namespace DataCast.Domain.Entities;

// A saved model applied to a new file; the scored file is kept in storage for download.
public class Prediction : BaseEntity
{
    // Nullable until ASP.NET Core Identity is added.
    public string? UserId { get; set; }

    public Guid AnalysisId { get; set; }
    public Analysis Analysis { get; set; } = null!;

    public required string FileName { get; set; }
    public required string ResultPath { get; set; }
    public int RowCount { get; set; }

    // Short summary for lists, e.g. how many rows were predicted "Yes"; stored as jsonb.
    public string? Summary { get; set; }
}
