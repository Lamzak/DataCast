namespace DataCast.Domain.Common;

// Rows that belong to one company; the database layer filters and stamps CompanyId automatically.
public interface ICompanyOwned
{
    Guid CompanyId { get; set; }
}
