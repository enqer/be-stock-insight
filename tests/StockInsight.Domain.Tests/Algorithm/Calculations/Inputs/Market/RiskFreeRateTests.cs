using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Inputs.Market;

public sealed class RiskFreeRateTests
{
    [Theory]
    [InlineData(2012, 6, 1, 0.045)]
    [InlineData(2020, 3, 31, 0.015)]
    [InlineData(2020, 4, 1, 0.005)]
    [InlineData(2023, 1, 15, 0.0675)]
    [InlineData(1999, 1, 1, 0.19)]
    public void Should_ReturnRateInForceOnDecisionDate_When_RateChangesOverTime(int year, int month, int day, double expected)
    {
        // Arrange
        var decisionDate = new DateOnly(year, month, day);

        // Act
        var result = _pattern.On(decisionDate);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void Should_RejectHistory_When_HistoryIsEmpty()
    {
        // Act
        var act = () => new RiskFreeRate([]);

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    [Fact]
    public void Should_RejectHistory_When_HistoryIsNotAscending()
    {
        // Act
        var act = () => new RiskFreeRate([new(new DateOnly(2020, 1, 1), 0.01), new(new DateOnly(2020, 1, 1), 0.02)]);

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    [Fact]
    public void Should_RejectHistory_When_RateIsNotFinite()
    {
        // Act
        var act = () => new RiskFreeRate([new(new DateOnly(2020, 1, 1), double.NaN)]);

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    private static readonly RiskFreeRate _pattern = new(
    [
        new(new DateOnly(2001, 1, 1), 0.19), new(new DateOnly(2012, 1, 1), 0.045), new(new DateOnly(2013, 1, 1), 0.0425),
        new(new DateOnly(2020, 1, 1), 0.015), new(new DateOnly(2020, 4, 1), 0.005), new(new DateOnly(2020, 6, 1), 0.001),
        new(new DateOnly(2023, 1, 1), 0.0675), new(new DateOnly(2023, 10, 1), 0.0575),
    ]);
}
