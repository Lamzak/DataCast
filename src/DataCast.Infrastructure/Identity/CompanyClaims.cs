using DataCast.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using DataCast.Infrastructure.Persistence;

namespace DataCast.Infrastructure.Identity;

// Claims in the login cookie, so every request and circuit knows its company without a database call.
public static class CompanyClaims
{
    public const string CompanyId = "company_id";
    public const string CompanyName = "company_name";
    public const string Role = "company_role";
}

internal sealed class CompanyClaimsFactory(
    UserManager<AppUser> users,
    IOptions<IdentityOptions> options,
    AppDbContext context)
    : UserClaimsPrincipalFactory<AppUser>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        var companyName = await context.Set<Company>()
            .Where(c => c.Id == user.CompanyId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync();

        identity.AddClaim(new Claim(CompanyClaims.CompanyId, user.CompanyId.ToString()));
        identity.AddClaim(new Claim(CompanyClaims.CompanyName, companyName ?? string.Empty));
        identity.AddClaim(new Claim(CompanyClaims.Role, user.Role.ToString()));
        return identity;
    }
}
