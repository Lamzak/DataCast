using System.Security.Claims;
using DataCast.Application.Common.Interfaces;
using DataCast.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace DataCast.Infrastructure.Identity;

// Scoped: one per Blazor circuit, HTTP request or background job.
public sealed class CurrentUser(IHttpContextAccessor httpContext) : ICurrentUser
{
    private ClaimsPrincipal? _principal;
    private Guid? _jobCompanyId;

    // Circuits set the user from their authentication state; plain requests fall back to HttpContext.
    public void SetUser(ClaimsPrincipal principal) => _principal = principal;

    // A background job has no user; it acts for the company that queued it.
    public void UseCompany(Guid companyId) => _jobCompanyId = companyId;

    public string? UserId => _jobCompanyId is null ? Principal?.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    public Guid? CompanyId => _jobCompanyId
        ?? (Guid.TryParse(Principal?.FindFirstValue(CompanyClaims.CompanyId), out var id) ? id : null);

    public string? CompanyName => _jobCompanyId is null ? Principal?.FindFirstValue(CompanyClaims.CompanyName) : null;

    public bool IsOwner => _jobCompanyId is null && Principal?.FindFirstValue(CompanyClaims.Role) == nameof(CompanyRole.Owner);

    private ClaimsPrincipal? Principal
    {
        get
        {
            var principal = _principal ?? httpContext.HttpContext?.User;
            return principal?.Identity?.IsAuthenticated == true ? principal : null;
        }
    }
}
