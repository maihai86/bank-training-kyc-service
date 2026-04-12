using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using MediatR;

namespace KycService.Application.Features.KycCase.Queries;

public sealed record GetKycCaseQuery(Guid KycCaseId) : IRequest<KycCaseResponse?>;

public sealed record KycDocumentDto(
    Guid Id,
    string DocumentType,
    string ExtractedName,
    DateOnly ExtractedDob,
    decimal OcrConfidence,
    bool IsAuthentic,
    DateTimeOffset SubmittedAt);

public sealed record KycCaseResponse(
    Guid Id,
    Guid UserId,
    string Status,
    string? RiskLevel,
    string? RejectionReason,
    DateTimeOffset InitiatedAt,
    DateTimeOffset? ApprovedAt,
    IReadOnlyList<KycDocumentDto> Documents);

public sealed class GetKycCaseQueryHandler(IKycRepository kycRepository)
    : IRequestHandler<GetKycCaseQuery, KycCaseResponse?>
{
    public async Task<KycCaseResponse?> Handle(
        GetKycCaseQuery request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken);

        if (kycCase is null) return null;

        var documents = kycCase.Documents
            .Select(d => new KycDocumentDto(
                d.Id,
                d.DocumentType.ToString(),
                d.ExtractedName,
                d.ExtractedDob,
                d.OcrConfidence,
                d.IsAuthentic,
                d.SubmittedAt))
            .ToList();

        return new KycCaseResponse(
            kycCase.Id.Value,
            kycCase.UserId,
            kycCase.Status.ToString(),
            kycCase.RiskLevel?.ToString(),
            kycCase.RejectionReason,
            kycCase.InitiatedAt,
            kycCase.ApprovedAt,
            documents);
    }
}
