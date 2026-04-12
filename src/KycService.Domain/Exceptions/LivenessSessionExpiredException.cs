namespace KycService.Domain.Exceptions;

public sealed class LivenessSessionExpiredException(string sessionId)
    : Exception($"Liveness session '{sessionId}' has expired or is no longer valid.");
