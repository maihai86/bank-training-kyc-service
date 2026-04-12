using KycService.Application.Features.AmlAlerts.Commands;
using KycService.Application.Features.AmlAlerts.Queries;
using MediatR;

namespace KycService.Api.Endpoints;

public static class AlertEndpoints
{
    public static RouteGroupBuilder MapAlertEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/",
            async (Guid? kycCaseId, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new GetAmlAlertsQuery(kycCaseId), ct);
                return Results.Ok(result);
            })
        .WithName("GetAmlAlerts")
        .WithSummary("List AML alerts, optionally filtered by KYC case")
        .RequireAuthorization("kyc:read");

        group.MapPost("/{id:guid}/resolve",
            async (Guid id, ResolveAlertRequest request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new ResolveAlertCommand(id, request.ResolutionNote, request.IsFalsePositive), ct);
                return Results.Ok(result);
            })
        .WithName("ResolveAmlAlert")
        .WithSummary("Resolve or mark an AML alert as false positive")
        .RequireAuthorization("kyc:write");

        return group;
    }
}

public sealed record ResolveAlertRequest(string ResolutionNote, bool IsFalsePositive = false);
