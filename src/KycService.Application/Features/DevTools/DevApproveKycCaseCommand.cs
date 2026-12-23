using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.ValueObjects;
using MediatR;

namespace KycService.Application.Features.DevTools;

/// <summary>
/// Development only: walks an existing case through the real domain transitions with fake evidence, because OCR and
/// liveness need Azure. The endpoint is mapped only in Development with DevTools:KycApproval=true.
/// </summary>
public sealed record DevApproveKycCaseCommand(Guid UserId, RiskLevel RiskLevel) : IRequest<DevApproveKycCaseResponse?>;

public sealed record DevApproveKycCaseResponse(Guid KycCaseId, Guid UserId, string Status);

public sealed class DevApproveKycCaseCommandHandler(
    IKycRepository kycRepository,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : IRequestHandler<DevApproveKycCaseCommand, DevApproveKycCaseResponse?>
{
    public async Task<DevApproveKycCaseResponse?> Handle(
        DevApproveKycCaseCommand request,
        CancellationToken cancellationToken)
    {
        // Null = the iam.user-registered event has not arrived. Do not create the case here: that would hide the gap.
        var kycCase = await kycRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (kycCase is null)
            return null;

        var now = DateTimeOffset.UtcNow;
        Ensure(kycCase.AddDocument(new KycDocument(
            Id: Guid.NewGuid(),
            DocumentType: DocumentType.NationalId,
            FileRef: "dev://none",
            ExtractedName: "DEV USER",
            ExtractedDob: new DateOnly(1990, 1, 1),
            ExtractedIdNumber: "DEV",
            ExtractedNationality: "VNM",
            OcrConfidence: 1m,
            IsAuthentic: true,
            SubmittedAt: now)));
        Ensure(kycCase.RecordLivenessResult(new Domain.Aggregates.KycCase.LivenessCheck(
            SessionId: "dev", FaceMatchScore: 1m, IsPassed: true, CompletedAt: now)));
        Ensure(kycCase.RecordSanctionsResult(Domain.Aggregates.KycCase.SanctionsResult.Clear()));
        Ensure(kycCase.Approve(request.RiskLevel));
        if (kycCase.Status == KycStatus.EddRequired)
            Ensure(kycCase.Approve(request.RiskLevel)); // second approval = EDD done

        foreach (var domainEvent in kycCase.DomainEvents)
            await eventPublisher.PublishAsync(domainEvent, cancellationToken);

        kycCase.ClearDomainEvents();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new DevApproveKycCaseResponse(kycCase.Id.Value, kycCase.UserId, kycCase.Status.ToString());
    }

    private static void Ensure(Domain.Common.Result result)
    {
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);
    }
}
