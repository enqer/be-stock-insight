using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Decisions.Pipeline;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class SeriesBuildTests
{
    [Fact]
    public void Should_MeasureDilutionByPositionInTheDecisionSeriesNotByPeriodIndex_When_PublicationsAreOutOfPeriodOrder()
    {
        // Arrange
        var start = new DateOnly(2010, 5, 15);
        var dates = TestQuarters.Dates(9, start);
        (dates[4], dates[5]) = (dates[5], dates[4]);
        var shares = Enumerable.Range(0, 9).Select(x => (double?)(100 + x)).ToArray();

        // Act
        var series = CompanyPipeline.BuildSeries(
            TestQuarters.With([(x => x.Shares, shares)], publicationDates: dates), PriceSeries.Empty, PriceSeries.Empty, TestRiskFreeRate.Constant());

        // Assert
        series.Select(x => x.PeriodIndex).ShouldBe([0, 1, 2, 3, 5, 4, 6, 7, 8]);
        series[^1].Quality.Dilution!.Value.ShouldBe(108.0 / 105 - 1, 1e-15);
    }

    [Fact]
    public void Should_KeepPeriodOrder_When_ReportsArePublishedOnTheSameDay()
    {
        // Arrange
        var dates = TestQuarters.Dates(6, new DateOnly(2010, 5, 15));
        dates[3] = dates[2];

        // Act
        var series = CompanyPipeline.BuildSeries(
            TestQuarters.With([(x => x.Shares, TestQuarters.Repeat(100, 6))], publicationDates: dates), PriceSeries.Empty, PriceSeries.Empty, TestRiskFreeRate.Constant());

        // Assert
        series.Select(x => x.PeriodIndex).ShouldBe([0, 1, 2, 3, 4, 5]);
    }

    [Fact]
    public void Should_NotCreateDecision_When_PeriodHasNoPublicationDate()
    {
        // Arrange
        var dates = TestQuarters.Dates(4, new DateOnly(2010, 5, 15));
        dates[1] = "";

        // Act
        var series = CompanyPipeline.BuildSeries(TestQuarters.With([(x => x.Shares, TestQuarters.Repeat(1, 4))], publicationDates: dates),
            PriceSeries.Empty, PriceSeries.Empty, TestRiskFreeRate.Constant());

        // Assert
        series.Select(x => x.PeriodIndex).ShouldBe([0, 2, 3]);
    }
}
