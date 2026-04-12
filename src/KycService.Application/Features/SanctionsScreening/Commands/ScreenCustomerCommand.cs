using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Exceptions;
using KycService.Domain.ValueObjects;
using MediatR;

namespace KycService.Application.Features.SanctionsScreening.Commands;

public sealed record ScreenCustomerCommand(
    Guid KycCaseId,
    string FullName,
    DateOnly DateOfBirth,
    string Nationality) : IRequest<SanctionsScreeningResponse>, IKycCaseCommand;

public sealed record SanctionsScreeningResponse(
    bool IsMatch,
    string? MatchedList,
    decimal? MatchScore,
    string Status);

public sealed class ScreenCustomerCommandHandler(
    IKycRepository kycRepository,
    ISanctionsProvider sanctionsProvider,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : IRequestHandler<ScreenCustomerCommand, SanctionsScreeningResponse>
{
    public async Task<SanctionsScreeningResponse> Handle(
        ScreenCustomerCommand request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        // Screen against all lists concurrently
        var screeningTasks = new[]
        {
            sanctionsProvider.ScreenAsync(SanctionsList.Ofac, request.FullName, request.DateOfBirth, cancellationToken),
            sanctionsProvider.ScreenAsync(SanctionsList.Un, request.FullName, request.DateOfBirth, cancellationToken),
            sanctionsProvider.ScreenAsync(SanctionsList.Eu, request.FullName, request.DateOfBirth, cancellationToken),
            sanctionsProvider.ScreenAsync(SanctionsList.WorldCheck, request.FullName, request.DateOfBirth, cancellationToken)
        };

        var results = await Task.WhenAll(screeningTasks);

        var match = results.FirstOrDefault(r => r.IsMatch);
        var sanctionsResult = match is not null
            ? Domain.Aggregates.KycCase.SanctionsResult.Match(match.List, match.MatchedName!, match.Score)
            : Domain.Aggregates.KycCase.SanctionsResult.Clear();

        kycCase.RecordSanctionsResult(sanctionsResult);

        foreach (var domainEvent in kycCase.DomainEvents)
            await eventPublisher.PublishAsync(domainEvent, cancellationToken);

        kycCase.ClearDomainEvents();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new SanctionsScreeningResponse(
            sanctionsResult.IsMatch,
            sanctionsResult.MatchedList,
            sanctionsResult.IsMatch ? sanctionsResult.MatchScore : null,
            kycCase.Status.ToString());
    }
}
