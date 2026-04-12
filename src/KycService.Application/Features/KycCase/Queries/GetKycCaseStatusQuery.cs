using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using MediatR;

namespace KycService.Application.Features.KycCase.Queries;

public sealed record GetKycCaseStatusQuery(Guid KycCaseId) : IRequest<KycCaseStatusResponse?>;

public sealed record KycCaseStatusResponse(Guid KycCaseId, string Status, string? RejectionReason);

public sealed class GetKycCaseStatusQueryHandler(IKycRepository kycRepository)
    : IRequestHandler<GetKycCaseStatusQuery, KycCaseStatusResponse?>
{
    public async Task<KycCaseStatusResponse?> Handle(
        GetKycCaseStatusQuery request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken);

        return kycCase is null
            ? null
            : new KycCaseStatusResponse(kycCase.Id.Value, kycCase.Status.ToString(), kycCase.RejectionReason);
    }
}
