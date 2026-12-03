using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.CostOfCapital;

public sealed class WindowLeverageTests
{
    [Fact]
    public void Should_ReturnWindowMedian_When_WindowHasAtLeastFourQuarters()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Equity, [100, 100, 100, 100, 100]), (x => x.LongTermBorrowings, [10, 20, 30, 40, 500])]);

        // Act
        var result = WindowLeverage.At(sheet, 4);

        // Assert
        result.ShouldBe(new WindowLeverageValue(0.3, WindowLeverageSource.Window));
    }

    [Fact]
    public void Should_SubstituteCurrentLeverageAndReportCurrentSource_When_WindowHasFewerThanFourUsableQuarters()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Equity, [null, null, -5, 100]), (x => x.LongTermBorrowings, [10, 20, 30, 40])]);

        // Act
        var result = WindowLeverage.At(sheet, 3);

        // Assert
        result.ShouldBe(new WindowLeverageValue(0.4, WindowLeverageSource.Current));
    }

    [Fact]
    public void Should_ReportNoneSource_When_NothingIsComputable()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Equity, [-1.0]), (x => x.LongTermBorrowings, [10])]);

        // Act
        var result = WindowLeverage.At(sheet, 0);

        // Assert
        result.Source.ShouldBe(WindowLeverageSource.None);
    }
}
