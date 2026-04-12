using KycService.Domain.Aggregates.KycCase;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KycService.Infrastructure.Persistence.EfCore.Configurations;

public sealed class LivenessCheckConfiguration : IEntityTypeConfiguration<KycCase>
{
    public void Configure(EntityTypeBuilder<KycCase> builder)
    {
        builder.OwnsOne(x => x.LivenessCheck, lc =>
        {
            lc.Property(l => l.SessionId).HasColumnName("liveness_session_id");
            lc.Property(l => l.FaceMatchScore).HasColumnName("liveness_face_match_score").HasPrecision(5, 4);
            lc.Property(l => l.IsPassed).HasColumnName("liveness_is_passed");
            lc.Property(l => l.CompletedAt).HasColumnName("liveness_completed_at");
        });
    }
}
