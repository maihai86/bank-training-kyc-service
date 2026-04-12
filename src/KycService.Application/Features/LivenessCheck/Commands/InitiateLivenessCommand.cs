using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Domain.Exceptions;
using MediatR;

namespace KycService.Application.Features.LivenessCheck.Commands;

public sealed record InitiateLivenessCommand(Guid KycCaseId)
    : IRequest<InitiateLivenessResponse>, IKycCaseCommand;

public sealed record InitiateLivenessResponse(
    string SessionId,
    string ClientToken,
    DateTimeOffset ExpiresAt);

public sealed class InitiateLivenessCommandHandler(
    IKycRepository kycRepository,
    ILivenessService livenessService)
    : IRequestHandler<InitiateLivenessCommand, InitiateLivenessResponse>
{
    public async Task<InitiateLivenessResponse> Handle(
        InitiateLivenessCommand request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new Domain.Aggregates.KycCase.KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        _ = kycCase; // Validate case exists; further status checks can be added here

        var session = await livenessService.CreateSessionAsync(cancellationToken);

        return new InitiateLivenessResponse(session.SessionId, session.ClientToken, session.ExpiresAt);
    }
}
