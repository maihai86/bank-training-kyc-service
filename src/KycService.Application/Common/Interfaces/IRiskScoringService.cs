using KycService.Domain.ValueObjects;

namespace KycService.Application.Common.Interfaces;

public sealed record RiskScoringInput(
    string FullName,
    DateOnly DateOfBirth,
    CountryCode Nationality,
    bool IsPep,
    bool HasAdverseMedia,
    decimal ExpectedTransactionVolume = 0);

public sealed record RiskScoringOutput(RiskLevel RiskLevel, int Score, string[] Factors);

public interface IRiskScoringService
{
    Task<RiskScoringOutput> ComputeScoreAsync(
        RiskScoringInput input,
        CancellationToken cancellationToken = default);
}
