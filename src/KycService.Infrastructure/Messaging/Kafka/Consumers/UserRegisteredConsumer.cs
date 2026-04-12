using KycService.Application.Features.KycCase.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace KycService.Infrastructure.Messaging.Kafka.Consumers;

public sealed record UserRegisteredIntegrationEvent(Guid UserId, string Email, DateTimeOffset RegisteredAt);

public sealed class UserRegisteredConsumer(
    ISender mediator,
    ILogger<UserRegisteredConsumer> logger)
    : IConsumer<UserRegisteredIntegrationEvent>
{
    public async Task Consume(ConsumeContext<UserRegisteredIntegrationEvent> context)
    {
        logger.LogInformation(
            "Received UserRegistered event | UserId: {UserId}",
            context.Message.UserId);

        await mediator.Send(
            new InitiateKycCaseCommand(context.Message.UserId),
            context.CancellationToken);
    }
}
