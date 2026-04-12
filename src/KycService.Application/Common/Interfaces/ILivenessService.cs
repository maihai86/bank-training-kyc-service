namespace KycService.Application.Common.Interfaces;

public sealed record LivenessSessionResult(
    string SessionId,
    string ClientToken,
    DateTimeOffset ExpiresAt);

public sealed record LivenessCompletionResult(
    decimal FaceMatchScore,
    bool IsPassed,
    string? FailureReason = null);

public interface ILivenessService
{
    Task<LivenessSessionResult> CreateSessionAsync(CancellationToken cancellationToken = default);

    Task<LivenessCompletionResult> GetResultAsync(
        string sessionId,
        string resultToken,
        CancellationToken cancellationToken = default);
}
