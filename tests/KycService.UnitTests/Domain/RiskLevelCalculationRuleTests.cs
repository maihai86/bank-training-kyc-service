using KycService.Domain.Rules;
using KycService.Domain.ValueObjects;

namespace KycService.UnitTests.Domain;

public sealed class RiskLevelCalculationRuleTests
{
    private static CountryCode CountryOf(string code) => CountryCode.Create(code).Value!;

    [Fact]
    public void Calculate_IsPep_ShouldReturnPep()
    {
        var result = RiskLevelCalculationRule.Calculate(CountryOf("USA"), isPep: true, hasAdverseMedia: false);

        result.Should().Be(RiskLevel.Pep);
    }

    [Fact]
    public void Calculate_HighRiskCountry_ShouldReturnHigh()
    {
        var result = RiskLevelCalculationRule.Calculate(CountryOf("IRN"), isPep: false, hasAdverseMedia: false);

        result.Should().Be(RiskLevel.High);
    }

    [Fact]
    public void Calculate_AdverseMediaOnly_ShouldReturnMediumOrHigh()
    {
        var result = RiskLevelCalculationRule.Calculate(CountryOf("USA"), isPep: false, hasAdverseMedia: true);

        result.Should().Be(RiskLevel.High); // score 2 = High
    }

    [Fact]
    public void Calculate_NoRiskFactors_ShouldReturnLow()
    {
        var result = RiskLevelCalculationRule.Calculate(CountryOf("DEU"), isPep: false, hasAdverseMedia: false);

        result.Should().Be(RiskLevel.Low);
    }

    [Fact]
    public void Calculate_HighVolume_ShouldIncreaseScore()
    {
        var result = RiskLevelCalculationRule.Calculate(
            CountryOf("DEU"), isPep: false, hasAdverseMedia: false, transactionVolume: 2_000_000);

        result.Should().Be(RiskLevel.Medium);
    }
}
