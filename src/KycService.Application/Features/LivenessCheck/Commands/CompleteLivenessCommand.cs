using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Exceptions;
using MediatR;

namespace KycService.Application.Features.LivenessCheck.Commands;

public sealed record CompleteLivenessCommand(Guid KycCaseId, string LivenessResultToken)
    : IRequest<CompleteLivenessResponse>, IKycCaseCommand;

public sealed record CompleteLivenessResponse(
    Guid KycCaseId,
    string Status,
    decimal FaceMatchScore,
    bool IsPassed);

public sealed class CompleteLivenessCommandHandler(
    IKycRepository kycRepository,
    ILivenessService livenessService,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : IRequestHandler<CompleteLivenessCommand, CompleteLivenessResponse>
{
    public async Task<CompleteLivenessResponse> Handle(
        CompleteLivenessCommand request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        // Extract session ID from result token (format: sessionId:token)
        var parts = request.LivenessResultToken.Split(':', 2);
        var sessionId = parts[0];
        var token = parts.Length > 1 ? parts[1] : request.LivenessResultToken;

        var result = await livenessService.GetResultAsync(sessionId, token, cancellationToken);

        var livenessCheck = new Domain.Aggregates.KycCase.LivenessCheck(
            SessionId: sessionId,
            FaceMatchScore: result.FaceMatchScore,
            IsPassed: result.IsPassed,
            CompletedAt: DateTimeOffset.UtcNow);

        kycCase.RecordLivenessResult(livenessCheck);

        foreach (var domainEvent in kycCase.DomainEvents)
            await eventPublisher.PublishAsync(domainEvent, cancellationToken);

        kycCase.ClearDomainEvents();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CompleteLivenessResponse(
            kycCase.Id.Value,
            kycCase.Status.ToString(),
            result.FaceMatchScore,
            result.IsPassed);
    }
}
