using StockInsight.Infrastructure.Time;
using StockInsight.Tests.Shared;

namespace StockInsight.Infrastructure.Tests.Time;

public sealed class MarketTimeTests
{
    [Theory]
    [InlineData("2026-11-04T23:30:00Z", 2026, 11, 5)]
    [InlineData("2026-07-04T22:30:00Z", 2026, 7, 5)]
    [InlineData("2026-11-05T12:00:00Z", 2026, 11, 5)]
    public void Should_ReturnWarsawDateRatherThanUtcDate_When_ClockIsInUtc(string utcNow, int year, int month, int day)
    {
        // Arrange
        var time = new FixedTime(DateTimeOffset.Parse(utcNow, System.Globalization.CultureInfo.InvariantCulture));

        // Act
        var today = MarketTime.Today(time);

        // Assert
        today.ShouldBe(new DateOnly(year, month, day));
    }
}
