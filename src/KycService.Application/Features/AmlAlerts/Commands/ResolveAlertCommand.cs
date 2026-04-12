using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.AmlAlert;
using MediatR;

namespace KycService.Application.Features.AmlAlerts.Commands;

public sealed record ResolveAlertCommand(
    Guid AlertId,
    string ResolutionNote,
    bool IsFalsePositive = false) : IRequest<ResolveAlertResponse>;

public sealed record ResolveAlertResponse(Guid AlertId, string Status);

public sealed class ResolveAlertCommandHandler(
    IAmlAlertRepository alertRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ResolveAlertCommand, ResolveAlertResponse>
{
    public async Task<ResolveAlertResponse> Handle(
        ResolveAlertCommand request,
        CancellationToken cancellationToken)
    {
        var alert = await alertRepository.GetByIdAsync(
            new AmlAlertId(request.AlertId), cancellationToken)
            ?? throw new InvalidOperationException($"AML alert '{request.AlertId}' not found.");

        var result = request.IsFalsePositive
            ? alert.MarkAsFalsePositive(request.ResolutionNote)
            : alert.Resolve(request.ResolutionNote);

        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);

        await alertRepository.UpdateAsync(alert, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ResolveAlertResponse(alert.Id.Value, alert.Status.ToString());
    }
}
