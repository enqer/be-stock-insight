using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Decisions.Pipeline;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Enums;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class CompanyPipelineTests
{
    private static readonly PriceSeries _index = PriceSeries.Empty;

    [Fact]
    public void Should_RejectAsOutOfScopeBeforeAnyFileIsRead_When_CompanyIsOutOfScope()
    {
        // Act
        var outcome = CompanyPipeline.Evaluate("PZU", () => throw new InvalidOperationException("inputs must not be read"), _index, TestRiskFreeRate.Constant());

        // Assert
        outcome.ShouldBeOfType<RejectedCompany>().Stage.ShouldBe(RejectionStage.OutOfScope);
    }

    [Fact]
    public void Should_RejectWithTheRealReason_When_SeriesIsShort()
    {
        // Arrange
        var inputs = new CompanyInputs(TestQuarters.With([(x => x.Shares, TestQuarters.Repeat(1, 5))]), PriceSeries.Empty);

        // Act
        var outcome = CompanyPipeline.Evaluate("ABC", () => inputs, _index, TestRiskFreeRate.Constant());

        // Assert
        outcome.ShouldBeOfType<RejectedCompany>().Stage.ShouldBe(RejectionStage.TooFewPeriodsInSource);
    }

    [Fact]
    public void Should_ApplyOldGapCutAfterTheFullSeriesIsBuilt_When_SeriesHasOldGap()
    {
        // Arrange
        var labels = Enumerable.Range(0, 50).Select(x => TestQuarters.QuarterLabel(x < 20 ? x : x + 4)).ToArray();
        var dates = labels
            .Select(x => TestQuarters.QuarterEnd(x).AddDays(45))
            .Select(TestQuarters.Date)
            .ToArray();
        var sheet = TestQuarters.With([(x => x.Shares, TestQuarters.Repeat(1, 50))], labels, dates);
        var inputs = new CompanyInputs(sheet, PriceSeries.Empty);

        // Act
        var outcome = CompanyPipeline.Evaluate("ABC", () => inputs, _index, TestRiskFreeRate.Constant());

        // Assert
        var accepted = outcome.ShouldBeOfType<AcceptedCompany>();
        accepted.Series.Count.ShouldBe(30);
        accepted.Series[0].PeriodIndex.ShouldBe(20);
    }
}
