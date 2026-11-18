using DataCast.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DataCast.Infrastructure.Persistence;

// Short-lived contexts that already know the current company and user, so filters and stamps apply.
internal sealed class CompanyContextFactory(IDbContextFactory<AppDbContext> factory, ICurrentUser user)
{
    public async Task<AppDbContext> CreateAsync(CancellationToken cancellationToken)
    {
        var context = await factory.CreateDbContextAsync(cancellationToken);
        context.CompanyId = user.CompanyId;
        context.UserId = user.UserId;
        return context;
    }
}
