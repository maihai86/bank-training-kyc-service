using KycService.Domain.Aggregates.KycCase;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KycService.Infrastructure.Persistence.EfCore.Configurations;

public sealed class KycDocumentConfiguration : IEntityTypeConfiguration<KycCase>
{
    public void Configure(EntityTypeBuilder<KycCase> builder)
    {
        builder.OwnsMany(x => x.Documents, doc =>
        {
            doc.ToTable("kyc_documents");
            doc.WithOwner().HasForeignKey("kyc_case_id");
            doc.HasKey(d => d.Id);

            doc.Property(d => d.Id).HasColumnName("id").ValueGeneratedNever();
            doc.Property(d => d.DocumentType).HasColumnName("document_type").HasConversion<string>();
            doc.Property(d => d.FileRef).HasColumnName("file_ref");
            doc.Property(d => d.ExtractedName).HasColumnName("extracted_name");
            doc.Property(d => d.ExtractedDob).HasColumnName("extracted_dob");
            doc.Property(d => d.ExtractedIdNumber).HasColumnName("extracted_id_number");
            doc.Property(d => d.ExtractedNationality).HasColumnName("extracted_nationality");
            doc.Property(d => d.OcrConfidence).HasColumnName("ocr_confidence").HasPrecision(5, 4);
            doc.Property(d => d.IsAuthentic).HasColumnName("is_authentic");
            doc.Property(d => d.SubmittedAt).HasColumnName("submitted_at");
        });
    }
}
