using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Quality;

public sealed class CashFlowGapsTests
{
    private static IReadOnlyList<Quarter> Sheet(double?[] operating, double?[] investing, double?[] financing, double?[] total) =>
        TestQuarters.With([(x => x.OperatingCashFlow, operating), (x => x.InvestingCashFlow, investing), (x => x.FinancingCashFlow, financing), (x => x.TotalCashFlow, total)]);

    [Fact]
    public void Should_ClearCashFlowsOfPeriod_When_AllFourAreZero()
    {
        // Arrange
        var original = Sheet([10, 0, 30], [-5, 0, -7], [1, 0, 2], [6, 0, 25]);

        // Act
        var sheet = CashFlowGaps.ZeroCashFlowsAsMissing(original);

        // Assert
        sheet[1].OperatingCashFlow.ShouldBeNull();
        sheet[1].TotalCashFlow.ShouldBeNull();
        sheet[0].OperatingCashFlow.ShouldBe(10);
        original[1].OperatingCashFlow.ShouldBe(0);
    }

    [Fact]
    public void Should_KeepZeroBecauseItMayBeTrue_When_OnlyOperatingCashFlowIsZero()
    {
        // Arrange
        var original = Sheet([10, 0, 30], [-5, -3, -7], [1, 1, 2], [6, -2, 25]);

        // Act
        var sheet = CashFlowGaps.ZeroCashFlowsAsMissing(original);

        // Assert
        sheet[1].OperatingCashFlow.ShouldBe(0);
    }

    [Fact]
    public void Should_NotTreatMissingItemAsZero_When_OtherCashFlowsAreZero()
    {
        // Arrange
        var original = Sheet([null, null, null], [0, 0, 0], [0, 0, 0], [0, 0, 0]);

        // Act
        var sheet = CashFlowGaps.ZeroCashFlowsAsMissing(original);

        // Assert
        sheet[0].InvestingCashFlow.ShouldBe(0);
    }
}
