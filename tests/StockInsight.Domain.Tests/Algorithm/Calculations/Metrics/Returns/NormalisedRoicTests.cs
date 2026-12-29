using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Returns;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Returns;

public sealed class NormalisedRoicTests
{
    private static readonly IReadOnlyList<Quarter> _quarters = TestQuarters.With(
    [
        (x => x.Revenue, TestQuarters.Repeat(100, 16)),
        (x => x.Ebit, TestQuarters.Repeat(10, 16)),
    ]);

    [Fact]
    public void Should_DivideProfitAtTypicalMarginByAverageCapital_When_CurrentCapitalIsPositive()
    {
        // Act
        var result = NormalisedRoic.At(_quarters, 15, cycleYears: 3, investedCapital: 200, averageInvestedCapital: 250);

        // Assert
        result.Status.ShouldBe(MeasureStatus.Ok);
        result.Value!.Value.ShouldBe(400 * 0.1 * (1 - 0.19) / 250, 1e-12);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    [InlineData(null)]
    public void Should_BeMissing_When_CurrentCapitalIsNotPositiveAlthoughAverageIs(double? investedCapital)
    {
        // Act
        var result = NormalisedRoic.At(_quarters, 15, cycleYears: 3, investedCapital, averageInvestedCapital: 250);

        // Assert
        result.Status.ShouldBe(MeasureStatus.Missing);
    }
}
