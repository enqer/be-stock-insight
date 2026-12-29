using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Models;
using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Algorithm.Invariants;
using StockInsight.Domain.Algorithm.Invariants.Algebraic;
using StockInsight.Domain.Algorithm.Invariants.Economic;
using StockInsight.Domain.Algorithm.Invariants.Provenance;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Invariants;

public sealed class IdentityCheckTests
{
    private const double Tax = 0.19;

    private static DecisionPoint Healthy(string period = "Q2 2020", DateOnly? published = null)
    {
        const double ebit = 1000;
        const double capitalNow = 9000;
        const double capitalBefore = 7000;
        const double betaRegression = 0.8;
        const double windowLeverage = 0.5;
        const double currentLeverage = 1.2;
        const double riskFreeRate = 0.045;
        const double costOfDebt = 0.06;
        const double debtWeight = 0.4;
        var average = (capitalNow + capitalBefore) / 2;
        var betaUnlevered = Beta.Unlever(betaRegression, windowLeverage);
        var betaLevered = Beta.Relever(betaUnlevered, currentLeverage);
        var costOfEquity = riskFreeRate + 0.055 * betaLevered;

        var passing = TestDecision.Passing();
        return passing with
        {
            PeriodLabel = period,
            PeriodEnd = TestQuarters.QuarterEnd(period),
            PublicationDate = published ?? new DateOnly(2020, 8, 14),
            Returns = passing.Returns with { Roic = ebit * (1 - Tax) / average },
            Earnings = passing.Earnings with { TrailingEbit = ebit },
            Capital = passing.Capital with
            {
                InvestedCapital = capitalNow,
                InvestedCapitalYearAgo = capitalBefore,
                AverageInvestedCapital = average,
                Debt = new DebtValue(1200, DebtSource.Breakdown),
            },
            CostOfCapital = passing.CostOfCapital with
            {
                BetaRegression = betaRegression,
                BetaUnlevered = betaUnlevered,
                WindowLeverage = windowLeverage,
                WindowLeverageSource = WindowLeverageSource.Window,
                RiskFreeRate = riskFreeRate,
                Wacc = new WaccValue((1 - debtWeight) * costOfEquity + debtWeight * costOfDebt * (1 - Tax), new WaccComponents(costOfEquity, costOfDebt, betaLevered, currentLeverage, debtWeight)),
            },
        };
    }

    private static IReadOnlyList<AcceptedCompany> Universe(params DecisionPoint[] points) => [new AcceptedCompany("TST", points, PriceSeries.Empty)];

    private static DecisionPoint[] Quarterly(int count, int offsetDays) =>
    [
        .. Enumerable.Range(0, count).Select(x =>
        {
            var label = TestQuarters.QuarterLabel(60 + x);
            return Healthy(label, TestQuarters.QuarterEnd(label).AddDays(offsetDays));
        }),
    ];

    [Fact]
    public void Should_HoldAllTenInPythonOrder_When_DataIsConsistent()
    {
        // Arrange
        var universe = Universe(Quarterly(12, 45));

        // Act
        var results = IdentityCheck.RunAll(universe);

        // Assert
        results.ShouldAllBe(x => x.Holds);
        results.Select(x => x.Name.Split(' ')[0]).ShouldBe(["T1", "T2", "T3", "T4", "T5", "T6", "T8", "T10", "T9", "T7"]);
    }

    [Fact]
    public void Should_BreakT1_When_RoicIsComputedOnPointCapital()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { Returns = point.Returns with { Roic = point.Earnings.TrailingEbit * (1 - Tax) / point.Capital.InvestedCapital } });

        // Act
        var result = RoicReproducible.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
        result.CheckedCount.ShouldBe(1);
    }

    [Fact]
    public void Should_BreakIdentityNotPass_When_ValueIsNaN()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { Returns = point.Returns with { Roic = double.NaN } });

        // Act
        var result = RoicReproducible.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_BreakT2_When_AverageCapitalIsNotMean()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { Capital = point.Capital with { AverageInvestedCapital = point.Capital.InvestedCapital } });

        // Act
        var result = AverageCapitalIsMean.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_AcceptShortHistoryInT2_When_YearAgoCapitalIsMissing()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { Capital = point.Capital with { InvestedCapitalYearAgo = null, AverageInvestedCapital = point.Capital.InvestedCapital } });

        // Act
        var result = AverageCapitalIsMean.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(0);
    }

    [Fact]
    public void Should_BreakT3_When_ComponentIsReplacedAfterTotal()
    {
        // Arrange
        var point = Healthy();
        var wacc = point.CostOfCapital.Wacc!;
        var universe = Universe(point with { CostOfCapital = point.CostOfCapital with { Wacc = wacc with { Components = wacc.Components with { CostOfEquity = wacc.Components.CostOfEquity + 0.01 } } } });

        // Act
        var result = WaccReproducible.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_BreakT4_When_RiskFreeRateComesFromAnotherPeriod()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { CostOfCapital = point.CostOfCapital with { RiskFreeRate = 0.50 } });

        // Act
        var result = CostOfEquityAboveRiskFree.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(120)]
    [InlineData(-10)]
    public void Should_HoldT5_When_FiscalYearShiftIsConstant(int offsetDays)
    {
        // Arrange
        var universe = Universe(Quarterly(12, offsetDays));

        // Act
        var result = PublicationOffsetConsistent.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(0);
        result.CheckedCount.ShouldBe(12);
    }

    [Fact]
    public void Should_BreakT5_When_DateIsOffCompanyConvention()
    {
        // Arrange
        var series = Quarterly(12, 45);
        series[5] = series[5] with { PublicationDate = series[5].PublicationDate.AddDays(400) };
        var universe = Universe(series);

        // Act
        var result = PublicationOffsetConsistent.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_SkipT5_When_SeriesIsTooShort()
    {
        // Arrange
        var universe = Universe(Quarterly(3, 45));

        // Act
        var result = PublicationOffsetConsistent.Check(universe);

        // Assert
        result.CheckedCount.ShouldBe(0);
    }

    [Fact]
    public void Should_BreakT6_When_DebtSourceIsUnassigned()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { Capital = point.Capital with { Debt = point.Capital.Debt with { Source = default } } });

        // Act
        var result = DebtSourceRecorded.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_CheckObservationInT6_When_DebtSourceIsAssigned()
    {
        // Arrange
        var universe = Universe(Healthy());

        // Act
        var result = DebtSourceRecorded.Check(universe);

        // Assert
        result.CheckedCount.ShouldBe(1);
    }

    [Fact]
    public void Should_BreakT9_When_WindowLeverageSourceIsUnassigned()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { CostOfCapital = point.CostOfCapital with { WindowLeverageSource = default } });

        // Act
        var result = WindowLeverageSourceRecorded.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_BreakT7_When_RoicIsOnNonPositiveCapital()
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { Capital = point.Capital with { AverageInvestedCapital = -100 } });

        // Act
        var result = CapitalPositiveWhenRoic.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
    }

    [Fact]
    public void Should_BreakT8_When_HistoricalBugOfReleveringAtSameLeverageRecurs()
    {
        // Arrange
        var point = Healthy();
        var wacc = point.CostOfCapital.Wacc!;
        var universe = Universe(point with { CostOfCapital = point.CostOfCapital with { Wacc = wacc with { Components = wacc.Components with { LeveredBeta = point.CostOfCapital.BetaRegression!.Value } } } });

        // Act
        var result = BetaReleveringIdentity.Check(universe);

        // Assert
        result.BrokenCount.ShouldBe(1);
        result.CheckedCount.ShouldBe(1);
    }

    [Theory]
    [InlineData(Beta.Floor)]
    [InlineData(Beta.Ceiling)]
    public void Should_SkipObservationsInT8_When_BetaIsClipped(double clipped)
    {
        // Arrange
        var point = Healthy();
        var universe = Universe(point with { CostOfCapital = point.CostOfCapital with { BetaUnlevered = clipped } });

        // Act
        var result = BetaReleveringIdentity.Check(universe);

        // Assert
        result.CheckedCount.ShouldBe(0);
    }

    [Fact]
    public void Should_BreakT10_When_WindowLeverageIsReplacedByCurrentLeverage()
    {
        // Arrange
        var series = Quarterly(12, 45).Select(x =>
        {
            var wacc = x.CostOfCapital.Wacc!;
            var current = wacc.Components.DebtToEquity;
            var unlevered = Beta.Unlever(x.CostOfCapital.BetaRegression!.Value, current);
            return x with { CostOfCapital = x.CostOfCapital with { WindowLeverage = current, BetaUnlevered = unlevered, Wacc = wacc with { Components = wacc.Components with { LeveredBeta = Beta.Relever(unlevered, current) } } } };
        }).ToArray();
        var universe = Universe(series);

        // Act
        var releveringResult = BetaReleveringIdentity.Check(universe);
        var result = WindowLeverageDiffersFromCurrent.Check(universe);

        // Assert
        releveringResult.Holds.ShouldBeTrue();
        result.BrokenCount.ShouldBe(1);
        result.Name.ShouldContain("(jest 0%)");
    }

    [Fact]
    public void Should_ReportShareInT10SoDropIsVisibleBeforeItBreaks_When_CheckingWindowLeverage()
    {
        // Arrange
        var universe = Universe(Quarterly(12, 45));

        // Act
        var result = WindowLeverageDiffersFromCurrent.Check(universe);

        // Assert
        result.Name.ShouldContain("(jest 100%)");
    }
}
