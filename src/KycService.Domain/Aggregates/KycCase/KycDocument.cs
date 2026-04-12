using KycService.Domain.ValueObjects;

namespace KycService.Domain.Aggregates.KycCase;

public sealed record KycDocument(
    Guid Id,
    DocumentType DocumentType,
    string FileRef,
    string ExtractedName,
    DateOnly ExtractedDob,
    string ExtractedIdNumber,
    string ExtractedNationality,
    decimal OcrConfidence,
    bool IsAuthentic,
    DateTimeOffset SubmittedAt);
