using System.Globalization;
using StockInsight.Domain.Algorithm.Strategy;

namespace StockInsight.Domain.Tests.Algorithm.Strategy;

public sealed class DecisionCalendarTests
{
    [Fact]
    public void Should_KeepStartDayOfMonth_When_ShorterMonthsCutItShort()
    {
        // Act
        var dates = DecisionCalendar.Monthly(new DateOnly(2026, 1, 31), new DateOnly(2026, 4, 30));

        // Assert
        dates.ShouldBe([new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30)]);
    }

    [Fact]
    public void Should_ReturnNoDates_When_EndIsBeforeStart()
    {
        // Act
        var dates = DecisionCalendar.Monthly(new DateOnly(2020, 1, 1), new DateOnly(2018, 6, 1));

        // Assert
        dates.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("2026-10-23", "2026-10-23", "2026-11-23")]
    [InlineData("2026-01-31", "2026-02-28", "2026-03-31")]
    [InlineData("2026-10-23", "2026-10-01", "2026-10-23")]
    public void Should_FindFirstMonthlyDecisionAfterDay_When_CountedFromStart(string start, string day, string expected)
    {
        // Act
        var next = DecisionCalendar.MonthlyAfter(Parse(start), Parse(day));

        // Assert
        next.ShouldBe(Parse(expected));
    }

    private static DateOnly Parse(string date) => DateOnly.Parse(date, CultureInfo.InvariantCulture);
}
