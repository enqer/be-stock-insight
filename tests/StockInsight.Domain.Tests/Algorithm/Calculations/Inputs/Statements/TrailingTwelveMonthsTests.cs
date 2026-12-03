using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Inputs.Statements;

public sealed class TrailingTwelveMonthsTests
{
    [Fact]
    public void Should_ReturnMissingNotPartialSum_When_WindowHasGap()
    {
        // Arrange
        var quarters = TestQuarters.With([(x => x.NetProfit, [1, 2, null, 4, 5, 6, 7])]);

        // Act
        var windowWithGap = TrailingTwelveMonths.Sum(quarters, 3, x => x.NetProfit);
        var fullWindow = TrailingTwelveMonths.Sum(quarters, 6, x => x.NetProfit);
        var windowBeforeStart = TrailingTwelveMonths.Sum(quarters, 2, x => x.NetProfit);
        var windowPastEnd = TrailingTwelveMonths.Sum(quarters, 7, x => x.NetProfit);

        // Assert
        windowWithGap.ShouldBeNull();
        fullWindow.ShouldBe(22);
        windowBeforeStart.ShouldBeNull();
        windowPastEnd.ShouldBeNull();
    }
}
