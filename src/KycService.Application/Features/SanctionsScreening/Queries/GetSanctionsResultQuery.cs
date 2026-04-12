using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Exceptions;
using MediatR;

namespace KycService.Application.Features.SanctionsScreening.Queries;

public sealed record GetSanctionsResultQuery(Guid KycCaseId) : IRequest<SanctionsResultResponse?>;

public sealed record SanctionsResultResponse(
    Guid KycCaseId,
    bool IsMatch,
    string? MatchedList,
    string? MatchedName,
    decimal MatchScore,
    DateTimeOffset ScreenedAt);

public sealed class GetSanctionsResultQueryHandler(IKycRepository kycRepository)
    : IRequestHandler<GetSanctionsResultQuery, SanctionsResultResponse?>
{
    public async Task<SanctionsResultResponse?> Handle(
        GetSanctionsResultQuery request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        if (kycCase.SanctionsResult is null) return null;

        return new SanctionsResultResponse(
            kycCase.Id.Value,
            kycCase.SanctionsResult.IsMatch,
            kycCase.SanctionsResult.MatchedList,
            kycCase.SanctionsResult.MatchedName,
            kycCase.SanctionsResult.MatchScore,
            kycCase.SanctionsResult.ScreenedAt);
    }
}
