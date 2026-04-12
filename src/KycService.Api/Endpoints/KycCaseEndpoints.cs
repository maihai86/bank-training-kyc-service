using KycService.Application.Features.KycCase.Commands;
using KycService.Application.Features.KycCase.Queries;
using MediatR;

namespace KycService.Api.Endpoints;

public static class KycCaseEndpoints
{
    public static RouteGroupBuilder MapKycCaseEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/", async (ISender sender, HttpContext ctx, CancellationToken ct) =>
        {
            var userId = GetUserId(ctx);
            var result = await sender.Send(new InitiateKycCaseCommand(userId), ct);
            return Results.Created($"/api/v1/kyc/cases/{result.KycCaseId}", result);
        })
        .WithName("InitiateKycCase")
        .WithSummary("Initiate a new KYC case for the authenticated user")
        .RequireAuthorization();

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetKycCaseQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("GetKycCase")
        .WithSummary("Get KYC case details")
        .RequireAuthorization();

        group.MapGet("/{id:guid}/status", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetKycCaseStatusQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("GetKycCaseStatus")
        .WithSummary("Get KYC case status")
        .RequireAuthorization();

        return group;
    }

    private static Guid GetUserId(HttpContext ctx)
    {
        var claim = ctx.User.FindFirst("sub") ?? ctx.User.FindFirst("user_id");
        return claim is not null && Guid.TryParse(claim.Value, out var id)
            ? id
            : throw new UnauthorizedAccessException("User ID claim not found in token.");
    }
}
