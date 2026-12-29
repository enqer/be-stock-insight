using StockInsight.Domain.Algorithm.Calculations.Metrics.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Returns;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Returns;

public sealed class RoicTests
{
    [Fact]
    public void Should_DivideByAverageOfNowAndFourQuartersAgoNotPointCapital_When_CapitalGrows()
    {
        // Arrange
        var sheet = TestQuarters.With(
        [
            (x => x.Ebit, TestQuarters.Repeat(25, 5)),
            (x => x.Equity, [100, 150, 200, 250, 300]),
            (x => x.Cash, TestQuarters.Repeat(1, 5)),
        ]);

        // Act
        var result = Roic.At(sheet, 4, minoritiesInsideEquity: true);

        // Assert
        result.Value.ShouldBe(100 * (1 - 0.19) / 200);
    }

    [Fact]
    public void Should_BeUnreliableNotHugeReturn_When_CapitalIsTinyAgainstAssets()
    {
        // Arrange
        var sheet = TestQuarters.With(
        [
            (x => x.Ebit, TestQuarters.Repeat(25, 4)),
            (x => x.Equity, TestQuarters.Repeat(5, 4)),
            (x => x.Cash, TestQuarters.Repeat(1, 4)),
            (x => x.TotalAssets, TestQuarters.Repeat(1000, 4)),
        ]);

        // Act
        var result = Roic.At(sheet, 3, minoritiesInsideEquity: true);

        // Assert
        result.Status.ShouldBe(MeasureStatus.Unreliable);
    }
}
