using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KycService.Infrastructure.Persistence.EfCore.Configurations;

public sealed class KycCaseConfiguration : IEntityTypeConfiguration<KycCase>
{
    public void Configure(EntityTypeBuilder<KycCase> builder)
    {
        builder.ToTable("kyc_cases");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(id => id.Value, value => new KycCaseId(value));

        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>();

        builder.Property(x => x.RiskLevel)
            .HasColumnName("risk_level")
            .HasConversion<string?>();

        builder.Property(x => x.RejectionReason).HasColumnName("rejection_reason");
        builder.Property(x => x.InitiatedAt).HasColumnName("initiated_at");
        builder.Property(x => x.ApprovedAt).HasColumnName("approved_at");

        builder.Property(x => x.Version)
            .HasColumnName("version")
            .IsConcurrencyToken();

        // Domain events are not persisted
        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("ix_kyc_cases_user_id");
    }
}
