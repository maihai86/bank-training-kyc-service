using KycService.Domain.ValueObjects;

namespace KycService.Application.Common.Interfaces;

public sealed record OcrExtractionResult(
    string Name,
    DateOnly DateOfBirth,
    string IdNumber,
    string Nationality,
    decimal Confidence,
    bool IsAuthentic,
    string? FailureReason = null)
{
    public static OcrExtractionResult Failed(string reason) =>
        new(string.Empty, default, string.Empty, string.Empty, 0, false, reason);
}

public interface IDocumentOcrService
{
    Task<OcrExtractionResult> ExtractDocumentDataAsync(
        Stream documentStream,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
