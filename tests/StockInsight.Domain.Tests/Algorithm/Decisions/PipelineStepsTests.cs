using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality.Enums;
using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Steps;
using StockInsight.Domain.Algorithm.Decisions.SeriesChecks.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class PipelineStepsTests
{
    private static CompanyInputs Inputs(int periods) => new(TestQuarters.With([], periodLabels: [.. Enumerable.Range(0, periods).Select(TestQuarters.QuarterLabel)]), PriceSeries.Empty);

    private static IReadOnlyList<DecisionPoint> Series(params string[] periods) =>
        [.. periods.Select(x => TestDecision.Passing() with { PeriodLabel = x })];

    private static SeriesQualityResult Quality(IReadOnlySet<string>? quarantine = null, string? continuousFrom = null) =>
        new(true, [], quarantine ?? new HashSet<string>(), continuousFrom);

    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void Should_RejectSource_When_ItHasFewerThanEightPeriods(int periods, bool rejected)
    {
        // Arrange
        var inputs = Inputs(periods);

        // Act
        var result = SourceLengthStep.Run(inputs);

        // Assert
        (result.Rejection is not null).ShouldBe(rejected);
    }

    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void Should_RejectSeries_When_ItHasFewerThanEightDecisionPoints(int count, bool rejected)
    {
        // Arrange
        var series = Series([.. Enumerable.Range(0, count).Select(x => "P" + x)]);

        // Act
        var result = MinDecisionsStep.Run(series);

        // Assert
        (result.Rejection is not null).ShouldBe(rejected);
    }

    [Fact]
    public void Should_Throw_When_ValueOfRejectedStepIsRead()
    {
        // Arrange
        var rejected = SourceLengthStep.Run(Inputs(1));

        // Act
        var act = () => rejected.Value;

        // Assert
        Should.Throw<InvalidOperationException>(act);
    }

    [Fact]
    public void Should_KeepInputOrderInPublicationOrder_When_PeriodsArePublishedOnTheSameDay()
    {
        // Arrange
        var day = new DateOnly(2020, 5, 15);
        var periods = new[] { "Q1 2020", "Q4 2019", "Q3 2019" }
            .Select((x, i) => new PeriodMeasures(x, default, i == 2 ? day.AddDays(-30) : day, i, null, null, null, null, null, ShareBase.Unified))
            .ToList();

        // Act
        var ordered = PublicationOrderStep.Run(periods);

        // Assert
        ordered.Select(x => x.PeriodLabel).ShouldBe(["Q3 2019", "Q1 2020", "Q4 2019"]);
    }

    [Fact]
    public void Should_RemoveOnlyTheListedPeriods_When_QuarantineIsApplied()
    {
        // Arrange
        var series = Series("A", "B", "C");
        var quality = Quality(new HashSet<string> { "B" });

        // Act
        var remaining = QuarantineStep.Run(series, quality);

        // Assert
        remaining.Select(x => x.PeriodLabel).ShouldBe(["A", "C"]);
    }

    [Fact]
    public void Should_StartContinuityCutAtTheLastOccurrenceOfTheLabel_When_LabelRepeats()
    {
        // Arrange
        var series = Series("A", "B", "C", "B", "D");
        var quality = Quality(continuousFrom: "B");

        // Act
        var remaining = ContinuityCutStep.Run(series, quality);

        // Assert
        remaining.Select(x => x.PeriodLabel).ShouldBe(["B", "D"]);
    }

    [Fact]
    public void Should_KeepTheSeries_When_ContinuityCutHasNoMatchingLabel()
    {
        // Arrange
        var series = Series("A", "B");
        var quality = Quality(continuousFrom: "X");

        // Act
        var remaining = ContinuityCutStep.Run(series, quality);

        // Assert
        remaining.Select(x => x.PeriodLabel).ShouldBe(["A", "B"]);
    }
}
