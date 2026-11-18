using DataCast.Domain.Common;

namespace DataCast.Domain.Entities;

// A single-use link an owner gives a colleague; only a hash of the token is stored.
public class Invitation : BaseEntity, ICompanyOwned, IUserOwned
{
    public Guid CompanyId { get; set; }

    // The owner who created the invitation.
    public string? UserId { get; set; }

    public required string Email { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
}
