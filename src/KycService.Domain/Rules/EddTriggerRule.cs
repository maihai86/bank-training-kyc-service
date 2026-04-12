using KycService.Domain.ValueObjects;

namespace KycService.Domain.Rules;

public static class EddTriggerRule
{
    public static bool RequiresEdd(RiskLevel riskLevel) =>
        riskLevel is RiskLevel.High or RiskLevel.Pep;
}
