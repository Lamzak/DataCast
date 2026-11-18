using DataCast.Domain.Common;
using DataCast.Domain.Enums;

namespace DataCast.Domain.Entities;

public class DatasetColumn : BaseEntity, ICompanyOwned
{
    public Guid CompanyId { get; set; }

    public Guid DatasetId { get; set; }
    public Dataset Dataset { get; set; } = null!;

    public required string Name { get; set; }
    public int Ordinal { get; set; }
    public ColumnDataType DataType { get; set; }

    public int MissingCount { get; set; }
    public int DistinctCount { get; set; }
}
