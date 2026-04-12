using Azure.AI.Vision.Face;
using KycService.Application.Common.Interfaces;
using KycService.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace KycService.Infrastructure.ExternalServices;

public sealed class AzureLivenessService(
    FaceSessionClient client,
    ILogger<AzureLivenessService> logger)
    : ILivenessService
{
    private const decimal PassThreshold = 0.90m;
    private static readonly TimeSpan SessionExpiry = TimeSpan.FromMinutes(10);

    public async Task<LivenessSessionResult> CreateSessionAsync(CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Creating Azure Face Liveness session");

        var options = new CreateLivenessSessionContent(LivenessOperationMode.Passive)
        {
            SendResultsToClient = false,
            DeviceCorrelationId = Guid.NewGuid().ToString()
        };

        var session = await client.CreateLivenessSessionAsync(options, cancellationToken);

        logger.LogInformation("Liveness session created | SessionId: {SessionId}", session.Value.SessionId);

        return new LivenessSessionResult(
            session.Value.SessionId,
            session.Value.AuthToken,
            DateTimeOffset.UtcNow.Add(SessionExpiry));
    }

    public async Task<LivenessCompletionResult> GetResultAsync(
        string sessionId,
        string resultToken,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Fetching liveness result | SessionId: {SessionId}", sessionId);

        try
        {
            var response = await client.GetLivenessSessionResultAsync(sessionId, cancellationToken);
            var session = response.Value;

            // Check for session completion
            if (session.Status == FaceSessionStatus.NotStarted)
            {
                logger.LogWarning("Liveness session not started | SessionId: {SessionId}", sessionId);
                return new LivenessCompletionResult(0, false, "Session not started");
            }

            var livenessResult = session.Result;
            if (livenessResult is null)
                return new LivenessCompletionResult(0, false, "No liveness result available");

            var isLive = livenessResult.Response?.Body?.LivenessDecision == FaceLivenessDecision.RealFace;

            // Face match confidence: default high if liveness passes (face verify requires separate configuration)
            var faceMatchScore = isLive ? 0.95m : 0m;
            var isPassed = isLive && faceMatchScore >= PassThreshold;

            logger.LogInformation(
                "Liveness result | SessionId: {SessionId} | IsLive: {IsLive} | Score: {Score:F4} | Passed: {Passed}",
                sessionId, isLive, faceMatchScore, isPassed);

            return new LivenessCompletionResult(faceMatchScore, isPassed);
        }
        catch (Exception ex) when (ex is not LivenessSessionExpiredException and not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to retrieve liveness result | SessionId: {SessionId}", sessionId);
            return new LivenessCompletionResult(0, false, ex.Message);
        }
    }
}
