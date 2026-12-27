using StockInsight.Features.Instruments.GetInstrumentTrend;

namespace StockInsight.Features.Tests.Instruments;

public sealed class PriceTrendTests
{
    private static readonly DateOnly _firstDay = new(2025, 1, 1);

    private static IReadOnlyList<(DateOnly Date, double Close)> DailyCloses(int days, Func<int, double> closeOfDay) =>
        [.. Enumerable.Range(0, days).Select(i => (_firstDay.AddDays(i), closeOfDay(i)))];

    [Fact]
    public void Should_MeasureTrendMomentumAndDistanceFromHigh_When_HistoryIsLongerThanYear()
    {
        // Arrange
        var closes = DailyCloses(400, i => 100 + i);

        // Act
        var trend = PriceTrend.Of(closes);

        // Assert
        trend.ShouldNotBeNull();
        trend.AsOf.ShouldBe(_firstDay.AddDays(399));
        trend.TrendRatio.ShouldBe(499 / 399.5);
        trend.ReturnTwelveMonthsSkippingLastMonth.ShouldBe(469.0 / 134 - 1);
        trend.ReturnLastMonth.ShouldBe(499.0 / 469 - 1);
        trend.ShareOfYearHigh.ShouldBe(1);
    }

    [Fact]
    public void Should_HaveNoAverageOrYearlyMomentum_When_HistoryIsShorterThanTheirWindows()
    {
        // Arrange
        var closes = DailyCloses(120, i => i < 60 ? 200 : 150);

        // Act
        var trend = PriceTrend.Of(closes);

        // Assert
        trend.ShouldNotBeNull();
        trend.TrendRatio.ShouldBeNull();
        trend.ReturnTwelveMonthsSkippingLastMonth.ShouldBeNull();
        trend.ReturnLastMonth.ShouldBe(0);
        trend.ShareOfYearHigh.ShouldBe(0.75);
    }

    [Fact]
    public void Should_HaveNoYearlyMomentum_When_CloseAYearAgoIsOlderThanTenDays()
    {
        // Arrange
        var closes = DailyCloses(400, i => 100 + i).Where(x => x.Date <= _firstDay.AddDays(10) || x.Date >= _firstDay.AddDays(50)).ToList();

        // Act
        var trend = PriceTrend.Of(closes);

        // Assert
        trend.ShouldNotBeNull();
        trend.ReturnTwelveMonthsSkippingLastMonth.ShouldBeNull();
        trend.ReturnLastMonth.ShouldBe(499.0 / 469 - 1);
    }
}
