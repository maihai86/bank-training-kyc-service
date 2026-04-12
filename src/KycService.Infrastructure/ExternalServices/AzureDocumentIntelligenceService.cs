using Azure;
using Azure.AI.DocumentIntelligence;
using KycService.Application.Common.Interfaces;
using KycService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace KycService.Infrastructure.ExternalServices;

public sealed class AzureDocumentIntelligenceService(
    DocumentIntelligenceClient client,
    ILogger<AzureDocumentIntelligenceService> logger)
    : IDocumentOcrService
{
    private const decimal AuthenticityThreshold = 0.85m;

    public async Task<OcrExtractionResult> ExtractDocumentDataAsync(
        Stream documentStream,
        DocumentType documentType,
        CancellationToken cancellationToken = default)
    {
        var modelId = documentType switch
        {
            DocumentType.NationalId => "prebuilt-idDocument",
            DocumentType.Passport => "prebuilt-idDocument",
            DocumentType.DrivingLicense => "prebuilt-idDocument",
            _ => throw new ArgumentOutOfRangeException(nameof(documentType), documentType, null)
        };

        logger.LogInformation("Starting OCR extraction | DocumentType: {Type}", documentType);
        var sw = Stopwatch.StartNew();

        try
        {
            var content = BinaryData.FromStream(documentStream);
            var operation = await client.AnalyzeDocumentAsync(
                WaitUntil.Completed,
                modelId,
                content,
                cancellationToken: cancellationToken);

            sw.Stop();
            logger.LogInformation("OCR completed in {ElapsedMs}ms", sw.ElapsedMilliseconds);

            var result = operation.Value;
            var doc = result.Documents.Count > 0 ? result.Documents[0] : null;

            if (doc is null)
                return OcrExtractionResult.Failed("No document detected in image.");

            var fields = doc.Fields;

            var firstName = fields.TryGetValue("FirstName", out var fn) ? fn.Content : null;
            var lastName = fields.TryGetValue("LastName", out var ln) ? ln.Content : null;
            var name = firstName is not null && lastName is not null
                ? $"{firstName} {lastName}"
                : fields.TryGetValue("Name", out var n) ? n.Content : string.Empty;

            var dobRaw = fields.TryGetValue("DateOfBirth", out var dob) ? dob.Content : null;
            var idNumber = fields.TryGetValue("DocumentNumber", out var dn) ? dn.Content : string.Empty;
            var nationality = fields.TryGetValue("Nationality", out var nat) ? nat.Content : string.Empty;

            var confidence = (decimal)doc.Confidence;
            var isAuthentic = confidence >= AuthenticityThreshold;

            return new OcrExtractionResult(
                Name: name ?? string.Empty,
                DateOfBirth: ParseDate(dobRaw),
                IdNumber: idNumber ?? string.Empty,
                Nationality: nationality ?? string.Empty,
                Confidence: confidence,
                IsAuthentic: isAuthentic);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            sw.Stop();
            logger.LogError(ex, "OCR extraction failed after {ElapsedMs}ms", sw.ElapsedMilliseconds);
            return OcrExtractionResult.Failed($"OCR extraction failed: {ex.Message}");
        }
    }

    private static DateOnly ParseDate(string? raw)
    {
        if (raw is null) return default;
        return DateOnly.TryParse(raw, out var date) ? date : default;
    }
}
