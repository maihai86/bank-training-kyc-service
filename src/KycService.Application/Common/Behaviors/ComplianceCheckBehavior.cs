using KycService.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace KycService.Application.Common.Behaviors;

/// <summary>
/// Marker interface for all KYC write commands requiring kyc:write scope.
/// </summary>
public interface IKycCaseCommand
{
    Guid KycCaseId { get; }
}

public sealed class ComplianceCheckBehavior<TRequest, TResponse>(
    ICurrentUserService currentUser,
    ILogger<ComplianceCheckBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is IKycCaseCommand kycCommand)
        {
            logger.LogInformation(
                "KYC compliance check | Command: {Command} | UserId: {UserId} | CaseId: {CaseId}",
                typeof(TRequest).Name,
                currentUser.UserId,
                kycCommand.KycCaseId);

            if (!currentUser.HasScope("kyc:write"))
                throw new UnauthorizedAccessException("Missing required scope: kyc:write");
        }

        return await next();
    }
}
