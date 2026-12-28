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

    [Fact]
    public void Should_DecideMonthlyFromStartDay_When_RangeIsChosen()
    {
        // Act
        var dates = BacktestCalendar.Between(new DateOnly(2019, 3, 4), new DateOnly(2019, 6, 3));

        // Assert
        dates.ShouldBe([new DateOnly(2019, 3, 4), new DateOnly(2019, 4, 4), new DateOnly(2019, 5, 4)]);
    }

    [Fact]
    public void Should_DecideOnFifteenthOfEveryMonth_When_RangeIsThesisRange()
    {
        // Act
        var dates = BacktestCalendar.Between(BacktestCalendar.EarliestStart, BacktestCalendar.ProductionEnd);

        // Assert
        (dates.Count, dates[0], dates[^1]).ShouldBe((175, new DateOnly(2012, 2, 15), new DateOnly(2026, 8, 15)));
        dates.ShouldAllBe(x => x.Day == 15);
    }
}
