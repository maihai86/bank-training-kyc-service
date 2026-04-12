using KycService.Domain.Common;

namespace KycService.Domain.Aggregates.KycCase.DomainEvents;

public sealed record SanctionsClearDomainEvent(KycCaseId KycCaseId, Guid UserId) : IDomainEvent;
