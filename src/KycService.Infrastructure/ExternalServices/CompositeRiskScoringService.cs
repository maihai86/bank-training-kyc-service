using KycService.Application.Common.Interfaces;
using KycService.Domain.Rules;
using KycService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace KycService.Infrastructure.ExternalServices;

public sealed class CompositeRiskScoringService(
    ILogger<CompositeRiskScoringService> logger)
    : IRiskScoringService
{
    public Task<RiskScoringOutput> ComputeScoreAsync(
        RiskScoringInput input,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Computing risk score | Name: {Name} | Nationality: {Nationality} | IsPep: {IsPep}",
            input.FullName, input.Nationality, input.IsPep);

        var factors = new List<string>();
        var score = 0;

        if (input.IsPep)
        {
            factors.Add("PEP status");
            var result = new RiskScoringOutput(RiskLevel.Pep, 10, [.. factors]);
            logger.LogInformation("Risk score computed | Level: {Level} | Score: {Score}", result.RiskLevel, result.Score);
            return Task.FromResult(result);
        }

        if (IsHighRiskCountry(input.Nationality.Value))
        {
            factors.Add($"High-risk jurisdiction: {input.Nationality.Value}");
            score += 3;
        }

        if (input.HasAdverseMedia)
        {
            factors.Add("Adverse media found");
            score += 2;
        }

        if (input.ExpectedTransactionVolume > 1_000_000)
        {
            factors.Add($"High transaction volume: {input.ExpectedTransactionVolume:N0}");
            score += 1;
        }

        var riskLevel = RiskLevelCalculationRule.Calculate(
            input.Nationality, input.IsPep, input.HasAdverseMedia, input.ExpectedTransactionVolume);

        var output = new RiskScoringOutput(riskLevel, score, [.. factors]);
        logger.LogInformation("Risk score computed | Level: {Level} | Score: {Score}", output.RiskLevel, output.Score);
        return Task.FromResult(output);
    }

    private static bool IsHighRiskCountry(string countryCode) =>
        countryCode is "IRN" or "PRK" or "MMR" or "SYR" or "YEM" or "LBY" or "SDN" or "SOM";
}
