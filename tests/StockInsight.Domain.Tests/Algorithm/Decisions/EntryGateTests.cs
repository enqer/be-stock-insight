using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Gate;
using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions;
using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class EntryGateTests
{
    private static readonly DecisionPoint _passing = TestDecision.Passing();

    [Fact]
    public void Should_Pass_When_HeadroomIsAboveCostOfCapital()
    {
        // Act
        var verdict = EntryGate.Evaluate(_passing);

        // Assert
        verdict.Passed.ShouldBeTrue();
        verdict.Reason.ShouldBe(GateReason.Passed);
    }

    [Fact]
    public void Should_CheckEveryConditionInContractOrder_When_AnEarlierConditionFails()
    {
        // Arrange
        var point = _passing with { Quality = _passing.Quality with { DirectionCriteriaMet = 0, Dilution = null } };

        // Act
        var checks = EntryGate.CheckAll(point);

        // Assert
        checks.Select(x => x.Reason).ShouldBe(
            [GateReason.NoWacc, GateReason.Direction, GateReason.RoicNotAboveWacc, GateReason.RoiicBelowWacc, GateReason.Dilution, GateReason.EarningsAnomaly]);
        checks.Select(x => x.Status).ShouldBe(
            [ConditionStatus.Passed, ConditionStatus.Failed, ConditionStatus.Passed, ConditionStatus.Passed, ConditionStatus.Skipped, ConditionStatus.Passed]);
    }

    [Fact]
    public void Should_RejectWithNoWaccBeforeEveryOtherReason_When_WaccIsMissing()
    {
        // Arrange
        var noWacc = TestDecision.Passing(wacc: null);
        var point = noWacc with { Quality = noWacc.Quality with { DirectionCriteriaMet = 0, Dilution = 0.5 }, Returns = noWacc.Returns with { Roic = 0.001 } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(GateReason.NoWacc);
    }

    [Theory]
    [InlineData(0, GateReason.Direction)]
    [InlineData(1, GateReason.Direction)]
    [InlineData(2, GateReason.Passed)]
    [InlineData(3, GateReason.Passed)]
    public void Should_RequireTwoOfThreeDirectionCriteria(int hit, GateReason expected)
    {
        // Arrange
        var point = _passing with { Quality = _passing.Quality with { DirectionCriteriaMet = hit } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(expected);
    }

    [Fact]
    public void Should_RejectWithDirectionRatherThanPass_When_DirectionIsMissing()
    {
        // Arrange
        var point = _passing with { Quality = _passing.Quality with { DirectionCriteriaMet = null } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(GateReason.Direction);
    }

    [Theory]
    [InlineData(0.09)]
    [InlineData(null)]
    public void Should_RejectWithRoicNotAboveWacc_When_RoicEqualsWaccOrIsMissing(double? roic)
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roic = roic } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(GateReason.RoicNotAboveWacc);
    }

    [Fact]
    public void Should_SkipRoiicCondition_When_RoiicIsMissing()
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roiic = null } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Passed.ShouldBeTrue();
    }

    [Fact]
    public void Should_RejectWithRoiicBelowWacc_When_MeasuredRoiicIsLow()
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roiic = 0.05 } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(GateReason.RoiicBelowWacc);
    }

    [Theory]
    [InlineData(0.68)]
    [InlineData(null)]
    public void Should_NotTreatCashConversionAsGate(double? cashConversion)
    {
        // Arrange
        var point = _passing with { Quality = _passing.Quality with { CashConversion = cashConversion } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Passed.ShouldBeTrue();
    }

    [Theory]
    [InlineData(DilutionCondition.MaxYearOverYearDilution)]
    [InlineData(null)]
    public void Should_Pass_When_DilutionIsAtMostFivePercentOrMissing(double? dilution)
    {
        // Arrange
        var point = _passing with { Quality = _passing.Quality with { Dilution = dilution } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Passed.ShouldBeTrue();
    }

    [Fact]
    public void Should_RejectWithDilution_When_DilutionIsAboveFivePercent()
    {
        // Arrange
        var point = _passing with { Quality = _passing.Quality with { Dilution = 0.051 } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(GateReason.Dilution);
    }

    [Theory]
    [InlineData(0.30, 0.10)]
    [InlineData(0.30, null)]
    [InlineData(0.30, -0.05)]
    public void Should_Pass_When_RoicIsWithinItsOwnTypicalLevelOrTypicalLevelIsMissingOrNegative(double roic, double? normalisedRoic)
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roic = roic, NormalisedRoic = normalisedRoic } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Passed.ShouldBeTrue();
    }

    [Fact]
    public void Should_RejectWithEarningsAnomaly_When_RoicIsTooHighComparedWithItsOwnTypicalLevel()
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roic = 0.31, NormalisedRoic = 0.10 } };

        // Act
        var verdict = EntryGate.Evaluate(point);

        // Assert
        verdict.Reason.ShouldBe(GateReason.EarningsAnomaly);
    }

    [Fact]
    public void Should_CheckRoiicBeforeDilutionAndDilutionBeforeEarningsAnomaly()
    {
        // Arrange
        var all = _passing with { Returns = _passing.Returns with { Roiic = 0.01, Roic = 0.90, NormalisedRoic = 0.10 }, Quality = _passing.Quality with { Dilution = 0.5 } };
        var withoutRoiic = all with { Returns = all.Returns with { Roiic = null } };
        var withoutRoiicAndDilution = all with { Returns = all.Returns with { Roiic = null }, Quality = all.Quality with { Dilution = null } };

        // Act
        var allVerdict = EntryGate.Evaluate(all);
        var withoutRoiicVerdict = EntryGate.Evaluate(withoutRoiic);
        var withoutRoiicAndDilutionVerdict = EntryGate.Evaluate(withoutRoiicAndDilution);

        // Assert
        allVerdict.Reason.ShouldBe(GateReason.RoiicBelowWacc);
        withoutRoiicVerdict.Reason.ShouldBe(GateReason.Dilution);
        withoutRoiicAndDilutionVerdict.Reason.ShouldBe(GateReason.EarningsAnomaly);
    }

    [Fact]
    public void Should_ReturnNoQualityComponents_When_WaccIsMissing()
    {
        // Arrange
        var point = TestDecision.Passing(wacc: null);

        // Act
        var components = QualityComponents.From(point);

        // Assert
        components.ShouldBeNull();
    }

    [Fact]
    public void Should_ReturnNoQualityComponents_When_RoicIsMissing()
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roic = null } };

        // Act
        var components = QualityComponents.From(point);

        // Assert
        components.ShouldBeNull();
    }

    [Fact]
    public void Should_ReturnRawQualityComponentsWithMissingValuesStillMissing()
    {
        // Arrange
        var point = _passing with { Returns = _passing.Returns with { Roiic = null }, Quality = _passing.Quality with { CashConversion = null, DirectionCriteriaMet = 2 } };

        // Act
        var components = QualityComponents.From(point)!;

        // Assert
        components.Headroom.ShouldBe(0.20 / 0.09 - 1);
        components.Roiic.ShouldBeNull();
        components.CashConversion.ShouldBeNull();
        components.DirectionCriteriaMet.ShouldBe(2);
    }
}
