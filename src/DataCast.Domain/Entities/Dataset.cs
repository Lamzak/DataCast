using DataCast.Domain.Common;

namespace DataCast.Domain.Entities;

public class Dataset : BaseEntity, ICompanyOwned, IUserOwned
{
    public Guid CompanyId { get; set; }

    // Who uploaded it; the company owns it.
    public string? UserId { get; set; }

    public required string Name { get; set; }
    public required string OriginalFileName { get; set; }
    public required string StoragePath { get; set; }
    public long FileSizeBytes { get; set; }

    public int RowCount { get; set; }
    public int ColumnCount { get; set; }

    // File format and profiling result, stored as jsonb.
    public string? Format { get; set; }
    public string? Profile { get; set; }
    public double? QualityScore { get; set; }

    public List<DatasetColumn> Columns { get; set; } = [];
    public List<Analysis> Analyses { get; set; } = [];
}
