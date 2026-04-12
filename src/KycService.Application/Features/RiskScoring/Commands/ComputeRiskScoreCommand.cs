using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Exceptions;
using KycService.Domain.ValueObjects;
using MediatR;

namespace KycService.Application.Features.RiskScoring.Commands;

public sealed record ComputeRiskScoreCommand(
    Guid KycCaseId,
    string FullName,
    DateOnly DateOfBirth,
    string Nationality,
    bool IsPep,
    bool HasAdverseMedia,
    decimal ExpectedTransactionVolume = 0)
    : IRequest<ComputeRiskScoreResponse>, IKycCaseCommand;

public sealed record ComputeRiskScoreResponse(
    Guid KycCaseId,
    string RiskLevel,
    int Score,
    string[] Factors,
    string Status);

public sealed class ComputeRiskScoreCommandHandler(
    IKycRepository kycRepository,
    IRiskScoringService riskScoringService,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : IRequestHandler<ComputeRiskScoreCommand, ComputeRiskScoreResponse>
{
    public async Task<ComputeRiskScoreResponse> Handle(
        ComputeRiskScoreCommand request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        var nationalityResult = CountryCode.Create(request.Nationality);
        if (nationalityResult.IsFailure)
            throw new ArgumentException(nationalityResult.Error, nameof(request));

        var scoringInput = new RiskScoringInput(
            request.FullName,
            request.DateOfBirth,
            nationalityResult.Value!,
            request.IsPep,
            request.HasAdverseMedia,
            request.ExpectedTransactionVolume);

        var scoringOutput = await riskScoringService.ComputeScoreAsync(scoringInput, cancellationToken);

        var approveResult = kycCase.Approve(scoringOutput.RiskLevel);
        if (approveResult.IsFailure)
            throw new InvalidOperationException(approveResult.Error);

        foreach (var domainEvent in kycCase.DomainEvents)
            await eventPublisher.PublishAsync(domainEvent, cancellationToken);

        kycCase.ClearDomainEvents();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ComputeRiskScoreResponse(
            kycCase.Id.Value,
            scoringOutput.RiskLevel.ToString(),
            scoringOutput.Score,
            scoringOutput.Factors,
            kycCase.Status.ToString());
    }
}
