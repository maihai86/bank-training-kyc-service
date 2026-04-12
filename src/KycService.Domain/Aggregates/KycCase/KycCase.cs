using KycService.Domain.Aggregates.KycCase.DomainEvents;
using KycService.Domain.Common;
using KycService.Domain.ValueObjects;

namespace KycService.Domain.Aggregates.KycCase;

public sealed class KycCase : AggregateRoot<KycCaseId>
{
    public Guid UserId { get; private set; }
    public KycStatus Status { get; private set; }
    public RiskLevel? RiskLevel { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset InitiatedAt { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }

    private readonly List<KycDocument> _documents = [];
    public IReadOnlyList<KycDocument> Documents => _documents.AsReadOnly();

    private LivenessCheck? _livenessCheck;
    public LivenessCheck? LivenessCheck => _livenessCheck;

    private SanctionsResult? _sanctionsResult;
    public SanctionsResult? SanctionsResult => _sanctionsResult;

    private KycCase() { } // EF Core

    public static KycCase Initiate(KycCaseId id, Guid userId)
    {
        var kyc = new KycCase
        {
            Id = id,
            UserId = userId,
            Status = KycStatus.Initiated,
            InitiatedAt = DateTimeOffset.UtcNow
        };
        kyc.RaiseDomainEvent(new KycCaseInitiatedDomainEvent(id, userId));
        return kyc;
    }

    public Result AddDocument(KycDocument document)
    {
        if (Status == KycStatus.Approved)
            return Result.Failure("Cannot add documents to an approved case.");

        if (Status == KycStatus.Rejected)
            return Result.Failure("Cannot add documents to a rejected case.");

        if (_documents.Any(d => d.DocumentType == document.DocumentType))
            return Result.Failure($"Document type '{document.DocumentType}' already submitted.");

        _documents.Add(document);

        if (document.IsAuthentic)
        {
            RaiseDomainEvent(new DocumentVerifiedDomainEvent(Id, UserId, document.DocumentType));

            if (Status == KycStatus.Initiated)
                Status = KycStatus.DocumentSubmitted;
        }

        return Result.Success();
    }

    public Result RecordLivenessResult(LivenessCheck livenessCheck)
    {
        if (Status < KycStatus.DocumentSubmitted)
            return Result.Failure("Documents must be submitted before liveness check.");

        if (Status == KycStatus.Approved || Status == KycStatus.Rejected)
            return Result.Failure($"Cannot update liveness for a case in status '{Status}'.");

        _livenessCheck = livenessCheck;

        if (livenessCheck.IsPassed)
        {
            Status = KycStatus.LivenessPassed;
            RaiseDomainEvent(new LivenessPassedDomainEvent(Id, UserId, livenessCheck.FaceMatchScore));
        }
        else
        {
            Status = KycStatus.Rejected;
            RejectionReason = $"Liveness check failed: score={livenessCheck.FaceMatchScore:F2}";
            RaiseDomainEvent(new KycCaseRejectedDomainEvent(Id, UserId, RejectionReason));
        }

        return Result.Success();
    }

    public Result RecordSanctionsResult(SanctionsResult result)
    {
        if (Status < KycStatus.LivenessPassed)
            return Result.Failure("Liveness check must pass before sanctions screening.");

        _sanctionsResult = result;

        if (result.IsMatch)
        {
            Status = KycStatus.Rejected;
            RejectionReason = $"Sanctions match on {result.MatchedList}: {result.MatchedName}";
            RaiseDomainEvent(new KycCaseRejectedDomainEvent(Id, UserId, RejectionReason));
        }
        else
        {
            Status = KycStatus.SanctionsClear;
            RaiseDomainEvent(new SanctionsClearDomainEvent(Id, UserId));
        }

        return Result.Success();
    }

    public Result Approve(RiskLevel riskLevel)
    {
        if (Status != KycStatus.SanctionsClear && Status != KycStatus.EddRequired)
            return Result.Failure($"Cannot approve KYC case in status '{Status}'.");

        if (riskLevel == ValueObjects.RiskLevel.High || riskLevel == ValueObjects.RiskLevel.Pep)
        {
            if (Status == KycStatus.SanctionsClear)
            {
                Status = KycStatus.EddRequired;
                RaiseDomainEvent(new EddRequestedDomainEvent(Id, UserId, riskLevel));
                return Result.Success();
            }
        }

        Status = KycStatus.Approved;
        RiskLevel = riskLevel;
        ApprovedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new KycCaseApprovedDomainEvent(Id, UserId, riskLevel));
        return Result.Success();
    }

    public Result Reject(string reason)
    {
        if (Status == KycStatus.Approved)
            return Result.Failure("Cannot reject an already approved case.");

        Status = KycStatus.Rejected;
        RejectionReason = reason;
        RaiseDomainEvent(new KycCaseRejectedDomainEvent(Id, UserId, reason));
        return Result.Success();
    }
}
