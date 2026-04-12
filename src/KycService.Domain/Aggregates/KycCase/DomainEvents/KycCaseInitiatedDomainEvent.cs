using KycService.Domain.Common;

namespace KycService.Domain.Aggregates.KycCase.DomainEvents;

public sealed record KycCaseInitiatedDomainEvent(KycCaseId KycCaseId, Guid UserId) : IDomainEvent;
