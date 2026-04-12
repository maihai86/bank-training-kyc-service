using KycService.Domain.Aggregates.AmlAlert;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KycService.Infrastructure.Persistence.EfCore.Configurations;

public sealed class AmlAlertConfiguration : IEntityTypeConfiguration<AmlAlert>
{
    public void Configure(EntityTypeBuilder<AmlAlert> builder)
    {
        builder.ToTable("aml_alerts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(id => id.Value, value => new AmlAlertId(value));

        builder.Property(x => x.KycCaseId).HasColumnName("kyc_case_id");
        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.Severity).HasColumnName("severity").HasConversion<string>();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
        builder.Property(x => x.Description).HasColumnName("description");
        builder.Property(x => x.ResolutionNote).HasColumnName("resolution_note");
        builder.Property(x => x.RaisedAt).HasColumnName("raised_at");
        builder.Property(x => x.ResolvedAt).HasColumnName("resolved_at");

        builder.Property(x => x.Version)
            .HasColumnName("version")
            .IsConcurrencyToken();

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => x.KycCaseId).HasDatabaseName("ix_aml_alerts_kyc_case_id");
        builder.HasIndex(x => x.UserId).HasDatabaseName("ix_aml_alerts_user_id");
    }
}
