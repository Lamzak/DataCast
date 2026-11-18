using DataCast.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace DataCast.Infrastructure.Identity;

// An account belongs to exactly one company; the email is also the user name.
public sealed class AppUser : IdentityUser
{
    public Guid CompanyId { get; set; }
    public CompanyRole Role { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
