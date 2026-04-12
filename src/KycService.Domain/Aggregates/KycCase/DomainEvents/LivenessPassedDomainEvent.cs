using KycService.Domain.Common;

namespace KycService.Domain.Aggregates.KycCase.DomainEvents;

public sealed record LivenessPassedDomainEvent(
    KycCaseId KycCaseId,
    Guid UserId,
    decimal FaceMatchScore) : IDomainEvent;
