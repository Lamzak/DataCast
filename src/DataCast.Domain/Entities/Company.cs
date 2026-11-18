using DataCast.Domain.Common;

namespace DataCast.Domain.Entities;

// The tenant: colleagues in one company share its datasets, analyses and predictions.
public class Company : BaseEntity
{
    public required string Name { get; set; }
}
