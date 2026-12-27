using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Models;
using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetInstrumentAssessment;

namespace StockInsight.Features.Tests.Instruments;

public sealed class GetInstrumentAssessmentMappingTests
{
    private static readonly DecisionPoint _decision = DecisionWithDistinctMeasures();

    [Fact]
    public void Should_MapEveryMeasureToItsOwnField_When_DecisionIsAssessed()
    {
        // Act
        var decision = GetInstrumentAssessment.DecisionOf(_decision);

        // Assert
        decision.PeriodLabel.ShouldBe("Q1 2020");
        decision.PublicationDate.ShouldBe(new DateOnly(2020, 5, 15));
        decision.GateReason.ShouldBe(GateReason.Passed);
        decision.Conditions.Count.ShouldBe(6);
        decision.Roic.ShouldBe(0.20);
        decision.Wacc.ShouldBe(0.09);
        decision.Headroom.ShouldBe(0.20 / 0.09 - 1);
        decision.Roiic.ShouldBe(0.15);
        decision.NormalisedRoic.ShouldBe(0.18);
        decision.DirectionCriteriaMet.ShouldBe(2);
        decision.Dilution.ShouldBe(0.01);
        decision.CashConversion.ShouldBe(0.7);
        decision.LeveredBeta.ShouldBe(1.25);
        decision.IsFallbackBeta.ShouldBeFalse();
        decision.RiskFreeRate.ShouldBe(0.015);
    }

    [Fact]
    public void Should_ShowBetaUsedInWaccAndFlagFallback_When_RegressionBetaIsMissing()
    {
        // Arrange
        var fallback = _decision with { CostOfCapital = _decision.CostOfCapital with { BetaRegression = null } };

        // Act
        var decision = GetInstrumentAssessment.DecisionOf(fallback);

        // Assert
        decision.LeveredBeta.ShouldBe(1.25);
        decision.IsFallbackBeta.ShouldBeTrue();
    }

    private static DecisionPoint DecisionWithDistinctMeasures()
    {
        var passing = TestDecision.Passing();
        return passing with
        {
            CostOfCapital = passing.CostOfCapital with
            {
                BetaRegression = 1.4,
                Wacc = new WaccValue(0.09, new WaccComponents(CostOfEquity: 0.1, CostOfDebt: 0.05, LeveredBeta: 1.25, DebtToEquity: 0.2, DebtWeight: 0.1)),
            },
            Quality = passing.Quality with { DirectionCriteriaMet = 2, CashConversion = 0.7, Dilution = 0.01 },
        };
    }
}
