using DataCast.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataCast.Infrastructure.Persistence.Configurations;

internal sealed class DatasetConfiguration : IEntityTypeConfiguration<Dataset>
{
    public void Configure(EntityTypeBuilder<Dataset> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.UserId).HasMaxLength(450);
        builder.Property(d => d.Name).HasMaxLength(200).IsRequired();
        builder.Property(d => d.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(d => d.StoragePath).HasMaxLength(500).IsRequired();
        builder.Property(d => d.Delimiter).HasMaxLength(5);
        builder.Property(d => d.DecimalSeparator).HasMaxLength(1);
        builder.Property(d => d.Profile).HasColumnType("jsonb");

        builder.HasMany(d => d.Columns)
            .WithOne(c => c.Dataset)
            .HasForeignKey(c => c.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.Analyses)
            .WithOne(a => a.Dataset)
            .HasForeignKey(a => a.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(d => d.UserId);
        builder.HasIndex(d => d.CreatedAt);
    }
}
