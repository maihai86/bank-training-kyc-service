using KycService.Application.Features.SanctionsScreening.Commands;
using KycService.Application.Features.SanctionsScreening.Queries;
using MediatR;

namespace KycService.Api.Endpoints;

public static class SanctionsEndpoints
{
    public static RouteGroupBuilder MapSanctionsEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/sanctions",
            async (Guid id, ScreenCustomerRequest request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new ScreenCustomerCommand(
                    id,
                    request.FullName,
                    request.DateOfBirth,
                    request.Nationality), ct);
                return Results.Ok(result);
            })
        .WithName("ScreenCustomer")
        .WithSummary("Screen customer against OFAC, UN, EU, and WorldCheck sanctions lists")
        .RequireAuthorization();

        group.MapGet("/{id:guid}/sanctions",
            async (Guid id, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new GetSanctionsResultQuery(id), ct);
                return result is null ? Results.NotFound() : Results.Ok(result);
            })
        .WithName("GetSanctionsResult")
        .WithSummary("Get the sanctions screening result for a KYC case")
        .RequireAuthorization();

        return group;
    }
}

public sealed record ScreenCustomerRequest(string FullName, DateOnly DateOfBirth, string Nationality);
