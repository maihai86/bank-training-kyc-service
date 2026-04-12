namespace KycService.Domain.Aggregates.KycCase;

public sealed record LivenessCheck(
    string SessionId,
    decimal FaceMatchScore,
    bool IsPassed,
    DateTimeOffset CompletedAt);
