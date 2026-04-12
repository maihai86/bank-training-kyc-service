using KycService.Application.Common.Interfaces;
using MediatR;

namespace KycService.Application.Features.AmlAlerts.Queries;

public sealed record GetAmlAlertsQuery(Guid? KycCaseId = null) : IRequest<IReadOnlyList<AmlAlertDto>>;

public sealed record AmlAlertDto(
    Guid Id,
    Guid KycCaseId,
    Guid UserId,
    string Severity,
    string Status,
    string Description,
    string? ResolutionNote,
    DateTimeOffset RaisedAt,
    DateTimeOffset? ResolvedAt);

public sealed class GetAmlAlertsQueryHandler(IAmlAlertRepository alertRepository)
    : IRequestHandler<GetAmlAlertsQuery, IReadOnlyList<AmlAlertDto>>
{
    public async Task<IReadOnlyList<AmlAlertDto>> Handle(
        GetAmlAlertsQuery request,
        CancellationToken cancellationToken)
    {
        var alerts = request.KycCaseId.HasValue
            ? await alertRepository.GetByKycCaseIdAsync(request.KycCaseId.Value, cancellationToken)
            : [];

        return alerts
            .Select(a => new AmlAlertDto(
                a.Id.Value,
                a.KycCaseId,
                a.UserId,
                a.Severity.ToString(),
                a.Status.ToString(),
                a.Description,
                a.ResolutionNote,
                a.RaisedAt,
                a.ResolvedAt))
            .ToList();
    }
}
