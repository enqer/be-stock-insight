using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Inputs.Market;

public sealed class PriceSeriesLookupTests
{
    private static readonly PriceSeries _daily = new(
    [
        new(new DateOnly(2020, 1, 30), 10),
        new(new DateOnly(2020, 1, 31), 11),
        new(new DateOnly(2020, 1, 31), 10.5),
        new(new DateOnly(2020, 2, 27), 12),
        new(new DateOnly(2020, 3, 2), 13),
    ]);

    [Fact]
    public void Should_TakeLastReadingOfTheDay_When_LookingUpLastOnOrBefore()
    {
        // Act
        var afterLastReading = _daily.LastOnOrBefore(new DateOnly(2020, 2, 15));
        var onDayWithTwoReadings = _daily.LastOnOrBefore(new DateOnly(2020, 1, 31));
        var beforeFirstReading = _daily.LastOnOrBefore(new DateOnly(2020, 1, 29));

        // Assert
        afterLastReading!.Value.Close.ShouldBe(11);
        onDayWithTwoReadings!.Value.Close.ShouldBe(11);
        beforeFirstReading.ShouldBeNull();
    }

    [Fact]
    public void Should_TakeFirstReadingOfTheDay_When_LookingUpFirstOnOrAfter()
    {
        // Act
        var onDayWithTwoReadings = _daily.FirstOnOrAfter(new DateOnly(2020, 1, 31));
        var afterLastReading = _daily.FirstOnOrAfter(new DateOnly(2020, 3, 3));

        // Assert
        onDayWithTwoReadings!.Value.Close.ShouldBe(10.5);
        afterLastReading.ShouldBeNull();
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Should_RejectClose_When_CloseIsNotPositiveFiniteNumber(double close)
    {
        // Act
        var act = () => new PriceSeries([new(new DateOnly(2020, 1, 31), close)]);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
