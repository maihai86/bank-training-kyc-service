using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Exceptions;
using MediatR;

namespace KycService.Application.Features.RiskScoring.Queries;

public sealed record GetRiskProfileQuery(Guid KycCaseId) : IRequest<RiskProfileResponse?>;

public sealed record RiskProfileResponse(
    Guid KycCaseId,
    string? RiskLevel,
    string Status);

public sealed class GetRiskProfileQueryHandler(IKycRepository kycRepository)
    : IRequestHandler<GetRiskProfileQuery, RiskProfileResponse?>
{
    public async Task<RiskProfileResponse?> Handle(
        GetRiskProfileQuery request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        return new RiskProfileResponse(
            kycCase.Id.Value,
            kycCase.RiskLevel?.ToString(),
            kycCase.Status.ToString());
    }
}
