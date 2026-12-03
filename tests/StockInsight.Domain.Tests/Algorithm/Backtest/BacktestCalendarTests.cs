using StockInsight.Domain.Algorithm.Backtest;

namespace StockInsight.Domain.Tests.Algorithm.Backtest;

public sealed class BacktestCalendarTests
{
    [Fact]
    public void Should_HaveFiftyNineDatesOnFifteenthOfFebruaryMayAugustNovember_When_CalendarIsProduction()
    {
        // Act
        var dates = BacktestCalendar.Production();

        // Assert
        dates.Count.ShouldBe(59);
        dates[0].ShouldBe(new DateOnly(2012, 2, 15));
        dates[^1].ShouldBe(new DateOnly(2026, 8, 15));
        dates.ShouldAllBe(x => x.Day == 15 && x.Month % 3 == 2);
    }
}
