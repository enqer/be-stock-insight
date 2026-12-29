using StockInsight.Domain.Algorithm.Backtest.Performance;
using StockInsight.Domain.Algorithm.Backtest.Performance.Models;

namespace StockInsight.Domain.Tests.Algorithm.Backtest;

public sealed class PerformanceStatisticsTests
{
    [Fact]
    public void Should_UseCalendarYearsForCagrMeasureDrawdownFromPeakAndCountFallingPeriodsAsBad_When_CurveRisesFallsAndRecovers()
    {
        // Arrange
        CurvePoint[] curve =
        [
            new(new DateOnly(2020, 1, 1), 1.0, 0),
            new(new DateOnly(2020, 7, 1), 1.2, 10),
            new(new DateOnly(2021, 1, 1), 0.96, 10),
            new(new DateOnly(2022, 1, 1), 1.44, 10),
        ];

        // Act
        var statistics = PerformanceStatistics.From(curve);

        // Assert
        statistics.Cagr!.Value.ShouldBe(Math.Pow(1.44, 1 / (731 / 365.25)) - 1, 1e-15);
        statistics.MaxDrawdown.ShouldBe(0.96 / 1.2 - 1, 1e-15);
        statistics.BadPeriods.ShouldBe(1);
        statistics.EndMultiple.ShouldBe(1.44);
        statistics.MedianPositions.ShouldBe(10);
    }
}
