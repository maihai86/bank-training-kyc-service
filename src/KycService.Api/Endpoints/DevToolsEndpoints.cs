using KycService.Application.Features.DevTools;
using KycService.Domain.ValueObjects;
using MediatR;

namespace KycService.Api.Endpoints;

public static class DevToolsEndpoints
{
    /// <summary>Unauthenticated on purpose, so it needs both guards: Development and an explicit opt-in.</summary>
    public static void MapDevToolsEndpoints(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("DevTools:KycApproval"))
            return;

        app.MapPost("/dev/kyc/users/{userId:guid}/approve",
            async (Guid userId, RiskLevel? riskLevel, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new DevApproveKycCaseCommand(userId, riskLevel ?? RiskLevel.Low), ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            });
    }
}
