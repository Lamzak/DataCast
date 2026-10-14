using DataCast.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataCast.Infrastructure.Persistence.Configurations;

internal sealed class AnalysisConfiguration : IEntityTypeConfiguration<Analysis>
{
    public void Configure(EntityTypeBuilder<Analysis> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.UserId).HasMaxLength(450);
        builder.Property(a => a.Question).HasMaxLength(1000).IsRequired();
        builder.Property(a => a.TaskType).HasConversion<string>().HasMaxLength(40);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.TargetColumn).HasMaxLength(200);
        builder.Property(a => a.Plan).HasColumnType("jsonb");
        builder.Property(a => a.Metrics).HasColumnType("jsonb");
        builder.Property(a => a.Report).HasColumnType("jsonb");
        builder.Property(a => a.ModelPath).HasMaxLength(500);

        builder.HasIndex(a => a.UserId);
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => a.CreatedAt);
    }
}
