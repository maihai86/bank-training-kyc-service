using KycService.Domain.Common;
using KycService.Domain.ValueObjects;

namespace KycService.Domain.Aggregates.KycCase.DomainEvents;

public sealed record DocumentVerifiedDomainEvent(
    KycCaseId KycCaseId,
    Guid UserId,
    DocumentType DocumentType) : IDomainEvent;
