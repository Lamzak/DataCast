using System.Reflection;
using DataCast.Domain.Common;
using DataCast.Domain.Entities;
using DataCast.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DataCast.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser>(options)
{
    private static readonly MethodInfo ConfigureCompanyOwnedMethod =
        typeof(AppDbContext).GetMethod(nameof(ConfigureCompanyOwned), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Dataset> Datasets => Set<Dataset>();
    public DbSet<DatasetColumn> DatasetColumns => Set<DatasetColumn>();
    public DbSet<Analysis> Analyses => Set<Analysis>();
    public DbSet<Prediction> Predictions => Set<Prediction>();

    // Set by CompanyContextFactory. Without a company, company tables return no rows.
    public Guid? CompanyId { get; set; }
    public string? UserId { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var companyOwned = modelBuilder.Model.GetEntityTypes()
            .Where(t => typeof(ICompanyOwned).IsAssignableFrom(t.ClrType))
            .Select(t => t.ClrType)
            .ToList();
        foreach (var type in companyOwned)
            ConfigureCompanyOwnedMethod.MakeGenericMethod(type).Invoke(this, [modelBuilder]);
    }

    // Every query on these tables is limited to the current company; CompanyId is written once, on insert.
    private void ConfigureCompanyOwned<T>(ModelBuilder modelBuilder) where T : class, ICompanyOwned
    {
        var entity = modelBuilder.Entity<T>();
        entity.HasQueryFilter(e => e.CompanyId == CompanyId);
        entity.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(e => e.CompanyId);
        entity.Property(e => e.CompanyId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Stamp();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Stamp();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Stamp()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = now;
        }

        foreach (var entry in ChangeTracker.Entries<ICompanyOwned>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;
            if (entry.State == EntityState.Added && entry.Entity.CompanyId == Guid.Empty && CompanyId is { } companyId)
                entry.Entity.CompanyId = companyId;

            // A missing or foreign company is a bug in the caller, never something to save.
            if (entry.Entity.CompanyId == Guid.Empty)
                throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} was saved without a company.");
            if (CompanyId is { } current && entry.Entity.CompanyId != current)
                throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} belongs to another company.");
        }

        foreach (var entry in ChangeTracker.Entries<IUserOwned>())
        {
            if (entry.State == EntityState.Added && entry.Entity.UserId is null)
                entry.Entity.UserId = UserId;
        }
    }
}
