using StockInsight.Domain.Algorithm.Calculations.Numerics;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Numerics;

public sealed class StatisticsTests
{
    [Fact]
    public void Should_ReturnMeanOfMiddleTwo_When_CountIsEven()
    {
        // Act
        var result = Statistics.Median([1.0, 2, 3, 4]);

        // Assert
        result.ShouldBe(2.5);
    }

    [Fact]
    public void Should_ReturnMiddleValue_When_CountIsOdd()
    {
        // Act
        var result = Statistics.Median([3.0, 1, 2]);

        // Assert
        result.ShouldBe(2.0);
    }
}
