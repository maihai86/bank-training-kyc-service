using KycService.Application.Features.LivenessCheck.Commands;
using MediatR;

namespace KycService.Api.Endpoints;

public static class LivenessEndpoints
{
    public static RouteGroupBuilder MapLivenessEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/liveness/start",
            async (Guid id, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new InitiateLivenessCommand(id), ct);
                return Results.Ok(result);
            })
        .WithName("StartLiveness")
        .WithSummary("Create a liveness check session")
        .RequireAuthorization();

        group.MapPost("/{id:guid}/liveness/complete",
            async (Guid id, CompleteLivenessRequest request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new CompleteLivenessCommand(id, request.LivenessResultToken), ct);
                return Results.Ok(result);
            })
        .WithName("CompleteLiveness")
        .WithSummary("Complete liveness check with result token")
        .RequireAuthorization();

        return group;
    }
}

public sealed record CompleteLivenessRequest(string LivenessResultToken);
