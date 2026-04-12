using KycService.Domain.Common;
using KycService.Domain.ValueObjects;

namespace KycService.Domain.Aggregates.KycCase.DomainEvents;

public sealed record KycCaseApprovedDomainEvent(
    KycCaseId KycCaseId,
    Guid UserId,
    RiskLevel RiskLevel) : IDomainEvent;
