using MediatR;
using Microsoft.Extensions.Logging;

namespace KycService.Application.Common.Behaviors;

public sealed class AuditLoggingBehavior<TRequest, TResponse>(
    ILogger<AuditLoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        logger.LogInformation("KYC Audit | Executing {RequestName}", requestName);

        var response = await next();

        logger.LogInformation("KYC Audit | Completed {RequestName}", requestName);

        return response;
    }
}
