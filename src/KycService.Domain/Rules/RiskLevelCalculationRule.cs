using KycService.Domain.ValueObjects;

namespace KycService.Domain.Rules;

public static class RiskLevelCalculationRule
{
    private static readonly HashSet<string> HighRiskCountries =
    [
        "IRN", "PRK", "MMR", "SYR", "YEM", "LBY", "SDN", "SOM"
    ];

    public static RiskLevel Calculate(
        CountryCode nationality,
        bool isPep,
        bool hasAdverseMedia,
        decimal transactionVolume = 0)
    {
        if (isPep) return RiskLevel.Pep;

        var score = 0;

        if (HighRiskCountries.Contains(nationality.Value))
            score += 3;

        if (hasAdverseMedia)
            score += 2;

        if (transactionVolume > 1_000_000)
            score += 1;

        return score switch
        {
            0 => RiskLevel.Low,
            1 => RiskLevel.Medium,
            _ => RiskLevel.High
        };
    }
}
