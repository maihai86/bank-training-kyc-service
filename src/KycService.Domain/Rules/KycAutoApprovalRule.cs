using KycService.Domain.ValueObjects;

namespace KycService.Domain.Rules;

public static class KycAutoApprovalRule
{
    public static bool CanAutoApprove(RiskLevel riskLevel) =>
        riskLevel is RiskLevel.Low or RiskLevel.Medium;
}
