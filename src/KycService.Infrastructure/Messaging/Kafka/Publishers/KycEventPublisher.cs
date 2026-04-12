using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase.DomainEvents;
using KycService.Domain.Common;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace KycService.Infrastructure.Messaging.Kafka.Publishers;

public sealed record KycApprovedIntegrationEvent(
    Guid KycCaseId,
    Guid UserId,
    string RiskLevel,
    DateTimeOffset ApprovedAt);

public sealed record KycRejectedIntegrationEvent(
    Guid KycCaseId,
    Guid UserId,
    string Reason,
    DateTimeOffset RejectedAt);

public sealed record AmlAlertRaisedIntegrationEvent(
    Guid AlertId,
    Guid KycCaseId,
    Guid UserId,
    string Severity,
    DateTimeOffset RaisedAt);

public sealed class KycEventPublisher(
    ITopicProducer<KycApprovedIntegrationEvent> approvedProducer,
    ITopicProducer<KycRejectedIntegrationEvent> rejectedProducer,
    ILogger<KycEventPublisher> logger)
    : IEventPublisher
{
    public async Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        switch (domainEvent)
        {
            case KycCaseApprovedDomainEvent e:
                await approvedProducer.Produce(
                    new KycApprovedIntegrationEvent(
                        e.KycCaseId.Value,
                        e.UserId,
                        e.RiskLevel.ToString(),
                        DateTimeOffset.UtcNow),
                    cancellationToken);
                logger.LogInformation("Published KycApproved | UserId: {UserId}", e.UserId);
                break;

            case KycCaseRejectedDomainEvent e:
                await rejectedProducer.Produce(
                    new KycRejectedIntegrationEvent(
                        e.KycCaseId.Value,
                        e.UserId,
                        e.Reason,
                        DateTimeOffset.UtcNow),
                    cancellationToken);
                logger.LogInformation("Published KycRejected | UserId: {UserId}", e.UserId);
                break;

            default:
                logger.LogDebug(
                    "No integration event mapped for domain event {EventType}",
                    domainEvent.GetType().Name);
                break;
        }
    }
}
