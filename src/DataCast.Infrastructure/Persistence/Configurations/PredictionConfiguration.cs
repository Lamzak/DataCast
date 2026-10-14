using DataCast.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataCast.Infrastructure.Persistence.Configurations;

internal sealed class PredictionConfiguration : IEntityTypeConfiguration<Prediction>
{
    public void Configure(EntityTypeBuilder<Prediction> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId).HasMaxLength(450);
        builder.Property(p => p.FileName).HasMaxLength(260).IsRequired();
        builder.Property(p => p.ResultPath).HasMaxLength(500).IsRequired();
        builder.Property(p => p.Summary).HasColumnType("jsonb");

        builder.HasOne(p => p.Analysis)
            .WithMany(a => a.Predictions)
            .HasForeignKey(p => p.AnalysisId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.UserId);
        builder.HasIndex(p => p.CreatedAt);
    }
}
