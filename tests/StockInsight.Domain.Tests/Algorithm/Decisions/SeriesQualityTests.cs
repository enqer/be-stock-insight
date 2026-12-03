using System.Globalization;
using StockInsight.Domain.Algorithm.Decisions.SeriesChecks;
using StockInsight.Domain.Algorithm.Decisions.SeriesChecks.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class SeriesQualityTests
{
    private static SeriesQualityResult Evaluate(int count, int stepDays, (int At, int Days)[]? gaps = null)
    {
        var dates = new List<DateOnly> { new(2005, 5, 16) };
        for (var i = 1; i < count; i++)
        {
            var step = gaps?.FirstOrDefault(x => x.At == i) is { Days: > 0 } gap ? gap.Days : stepDays;
            dates.Add(dates[^1].AddDays(step));
        }

        var labels = dates
            .Select(x => x.AddDays(-45))
            .Select(x => string.Create(CultureInfo.InvariantCulture, $"Q{(x.Month - 1) / 3 + 1} {x.Year}"))
            .ToArray();

        return SeriesQuality.Evaluate(TestQuarters.With([], labels, [.. dates.Select(TestQuarters.Date)]));
    }

    [Fact]
    public void Should_PassWithoutRemarks_When_ReportingRhythmIsQuarterly()
    {
        // Act
        var result = Evaluate(40, 91);

        // Assert
        result.Applicable.ShouldBeTrue();
        result.ContinuousFromPeriod.ShouldBeNull();
        result.QuarantinedPeriods.ShouldBeEmpty();
    }

    [Fact]
    public void Should_BeUnusable_When_ReportingIsLessOftenThanQuarterly()
    {
        // Act
        var result = Evaluate(40, 182);

        // Assert
        result.Applicable.ShouldBeFalse();
        result.Reasons.ShouldContain(x => x.Contains("rzadsze niż kwartalne", StringComparison.Ordinal));
    }

    [Fact]
    public void Should_CutTheSeriesInsteadOfRejectingTheCompany_When_GapIsOld()
    {
        // Act
        var result = Evaluate(50, 91, [(20, 400)]);

        // Assert
        result.Applicable.ShouldBeTrue();
        result.ContinuousFromPeriod.ShouldNotBeNull();
    }

    [Fact]
    public void Should_RejectBecauseTooLittleRemains_When_GapIsRecent()
    {
        // Act
        var result = Evaluate(30, 91, [(25, 400)]);

        // Assert
        result.Applicable.ShouldBeFalse();
        result.ContinuousFromPeriod.ShouldBeNull();
    }

    [Fact]
    public void Should_QuarantineNotReject_When_FirstPublicationDateIsWrong()
    {
        // Act
        var result = Evaluate(40, 91, [(1, 300)]);

        // Assert
        result.Applicable.ShouldBeTrue();
        result.QuarantinedPeriods.Count.ShouldBe(1);
    }

    [Fact]
    public void Should_TreatOffsetAsConventionNotLookAhead_When_FiscalYearOffsetIsConstant()
    {
        // Arrange
        var labels = Enumerable.Range(0, 40).Select(TestQuarters.QuarterLabel).ToArray();
        var dates = labels
            .Select(x => TestQuarters.QuarterEnd(x).AddDays(200))
            .Select(TestQuarters.Date)
            .ToArray();
        var sheet = TestQuarters.With([], labels, dates);

        // Act
        var result = SeriesQuality.Evaluate(sheet);

        // Assert
        result.Applicable.ShouldBeTrue();
        result.QuarantinedPeriods.ShouldBeEmpty();
    }

    [Fact]
    public void Should_QuarantineWithoutAlsoCuttingTheSeries_When_FirstPeriodIsMisdated()
    {
        // Arrange
        var labels = Enumerable.Range(0, 21).Select(TestQuarters.QuarterLabel).ToArray();
        var dates = labels
            .Select((x, i) => TestQuarters.QuarterEnd(x).AddDays(i == 0 ? -105 : 45))
            .Select(TestQuarters.Date)
            .ToArray();
        var sheet = TestQuarters.With([], labels, dates);

        // Act
        var result = SeriesQuality.Evaluate(sheet);

        // Assert
        result.Applicable.ShouldBeTrue();
        result.QuarantinedPeriods.ShouldBe([labels[0]]);
        result.ContinuousFromPeriod.ShouldBeNull();
        result.Reasons.Count.ShouldBe(1);
    }

    [Fact]
    public void Should_TreatAsNoSeriesRatherThanGoodOne_When_PublicationDatesAreMissing()
    {
        // Arrange
        var sheet = TestQuarters.With([], ["Q1 2020", "Q2 2020"], ["", ""]);

        // Act
        var result = SeriesQuality.Evaluate(sheet);

        // Assert
        result.Applicable.ShouldBeFalse();
    }
}
