using KycService.Domain.Aggregates.KycCase;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KycService.Infrastructure.Persistence.EfCore.Configurations;

public sealed class SanctionsResultConfiguration : IEntityTypeConfiguration<KycCase>
{
    public void Configure(EntityTypeBuilder<KycCase> builder)
    {
        builder.OwnsOne(x => x.SanctionsResult, sr =>
        {
            sr.Property(s => s.IsMatch).HasColumnName("sanctions_is_match");
            sr.Property(s => s.MatchedList).HasColumnName("sanctions_matched_list");
            sr.Property(s => s.MatchedName).HasColumnName("sanctions_matched_name");
            sr.Property(s => s.MatchScore).HasColumnName("sanctions_match_score").HasPrecision(5, 4);
            sr.Property(s => s.ScreenedAt).HasColumnName("sanctions_screened_at");
        });
    }
}
