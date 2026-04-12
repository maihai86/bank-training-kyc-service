using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using MediatR;

namespace KycService.Application.Features.KycCase.Commands;

public sealed record InitiateKycCaseCommand(Guid UserId) : IRequest<InitiateKycCaseResponse>;

public sealed record InitiateKycCaseResponse(Guid KycCaseId, Guid UserId, string Status);

public sealed class InitiateKycCaseCommandHandler(
    IKycRepository kycRepository,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : IRequestHandler<InitiateKycCaseCommand, InitiateKycCaseResponse>
{
    public async Task<InitiateKycCaseResponse> Handle(
        InitiateKycCaseCommand request,
        CancellationToken cancellationToken)
    {
        var existing = await kycRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (existing is not null)
            return new InitiateKycCaseResponse(existing.Id.Value, existing.UserId, existing.Status.ToString());

        var id = KycCaseId.New();
        var kycCase = Domain.Aggregates.KycCase.KycCase.Initiate(id, request.UserId);

        await kycRepository.AddAsync(kycCase, cancellationToken);

        foreach (var domainEvent in kycCase.DomainEvents)
            await eventPublisher.PublishAsync(domainEvent, cancellationToken);

        kycCase.ClearDomainEvents();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new InitiateKycCaseResponse(id.Value, request.UserId, kycCase.Status.ToString());
    }
}
