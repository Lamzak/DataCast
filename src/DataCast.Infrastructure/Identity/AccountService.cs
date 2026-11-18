using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Accounts;
using DataCast.Application.Features.Members;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DataCast.Infrastructure.Identity;

// Sign-up and joining run on plain requests with the scoped context Identity uses; member lists use short-lived
// contexts because they run inside long-lived Blazor circuits.
internal sealed class AccountService(
    UserManager<AppUser> users,
    AppDbContext context,
    IDbContextFactory<AppDbContext> contexts)
    : IAccountService
{
    public async Task<Result<string>> RegisterAsync(string companyName, string email, string password, CancellationToken cancellationToken)
    {
        if (await users.FindByEmailAsync(email) is not null)
            return AccountErrors.EmailTaken;

        var company = await UnclaimedCompanyAsync(cancellationToken);
        if (company is null)
            context.Companies.Add(company = new Company { Name = companyName });
        else
            company.Name = companyName;

        // The company is saved in the same SaveChanges that creates the user, so a rejected password saves nothing.
        var user = new AppUser { UserName = email, Email = email, CompanyId = company.Id, Role = CompanyRole.Owner };
        return await CreateAsync(user, password);
    }

    public async Task<Result<string>> AcceptInvitationAsync(string token, string password, CancellationToken cancellationToken)
    {
        var invitation = await OpenInvitations(token).AsTracking().FirstOrDefaultAsync(cancellationToken);
        if (invitation is null)
            return AccountErrors.InvitationInvalid;
        if (await users.FindByEmailAsync(invitation.Email) is not null)
            return AccountErrors.EmailTaken;

        invitation.AcceptedAt = DateTime.UtcNow;
        var user = new AppUser
        {
            UserName = invitation.Email,
            Email = invitation.Email,
            EmailConfirmed = true,
            CompanyId = invitation.CompanyId,
            Role = CompanyRole.Member
        };
        return await CreateAsync(user, password);
    }

    public async Task<InvitationInfo?> FindInvitationAsync(string token, CancellationToken cancellationToken) =>
        await OpenInvitations(token)
            .Join(context.Companies, i => i.CompanyId, c => c.Id, (i, c) => new InvitationInfo(c.Name, i.Email, i.ExpiresAt))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = users.NormalizeEmail(email);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Users.AnyAsync(u => u.NormalizedEmail == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<MemberDto>> ListMembersAsync(Guid companyId, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Users.AsNoTracking()
            .Where(u => u.CompanyId == companyId)
            .OrderBy(u => u.Role == CompanyRole.Owner ? 0 : 1).ThenBy(u => u.CreatedAt)
            .Select(u => new MemberDto(u.Id, u.Email!, u.Role, u.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    // Their claims, logins and tokens go with them (cascade); their cookie fails the next security stamp check.
    public async Task<bool> RemoveMemberAsync(Guid companyId, string userId, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var deleted = await db.Users
            .Where(u => u.Id == userId && u.CompanyId == companyId && u.Role == CompanyRole.Member)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    // Invitations are read without the company filter here: the person opening the link is not signed in yet.
    private IQueryable<Invitation> OpenInvitations(string token)
    {
        var hash = InvitationTokens.Hash(token);
        var now = DateTime.UtcNow;
        return context.Invitations.IgnoreQueryFilters().AsNoTracking()
            .Where(i => i.TokenHash == hash && i.AcceptedAt == null && i.ExpiresAt > now);
    }

    // Rows from before accounts existed belong to a company without members; the very first sign-up takes it over.
    private async Task<Company?> UnclaimedCompanyAsync(CancellationToken cancellationToken)
    {
        if (await context.Users.AnyAsync(cancellationToken))
            return null;
        return await context.Companies.AsTracking().OrderBy(c => c.CreatedAt).FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Result<string>> CreateAsync(AppUser user, string password)
    {
        var created = await users.CreateAsync(user, password);
        if (created.Succeeded)
            return user.Id;

        var codes = created.Errors.Select(e => e.Code).ToList();
        if (codes.Any(c => c is "DuplicateUserName" or "DuplicateEmail"))
            return AccountErrors.EmailTaken;
        if (codes.Any(c => c is "InvalidUserName" or "InvalidEmail"))
            return AccountErrors.EmailInvalid;
        if (codes.Contains("PasswordTooShort"))
            return AccountErrors.PasswordTooShort;
        if (codes.Any(c => c.StartsWith("Password", StringComparison.Ordinal)))
            return AccountErrors.PasswordRejected;
        return Error.Unexpected("Account.CreateFailed", string.Join(", ", codes));
    }
}
