using StockInsight.Domain.Algorithm.Decisions.SeriesChecks;
using StockInsight.Domain.Algorithm.Decisions.SeriesChecks.Models;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class QualityRulesTests
{
    private static IReadOnlyList<ScheduledReport> Reports(params int[] gapsInDays)
    {
        var date = new DateOnly(2010, 5, 15);
        var reports = new List<ScheduledReport> { new(date, "P0", date.AddDays(-45)) };
        for (var i = 0; i < gapsInDays.Length; i++)
        {
            date = date.AddDays(gapsInDays[i]);
            reports.Add(new ScheduledReport(date, "P" + (i + 1), date.AddDays(-45)));
        }

        return reports;
    }

    [Fact]
    public void Should_RejectCadence_When_ThereAreNoGaps()
    {
        // Act
        var result = CadenceRule.Check([]);

        // Assert
        result.Rejection.ShouldNotBeNull();
    }

    [Theory]
    [InlineData(150, false)]
    [InlineData(151, true)]
    public void Should_RejectCadence_When_MedianGapIsAbove150Days(double gap, bool rejected)
    {
        // Act
        var result = CadenceRule.Check([gap, gap, gap]);

        // Assert
        (result.Rejection is not null).ShouldBe(rejected);
    }

    [Theory]
    [InlineData(225, false)]
    [InlineData(226, true)]
    public void Should_QuarantineFirstReportOnly_When_FirstGapIsAboveTwoAndAHalfMedianGaps(int firstGap, bool quarantined)
    {
        // Arrange
        var reports = Reports(firstGap, 90, 90, 90);
        var gapDays = PublicationSchedule.GapDays(reports);

        // Act
        var result = FirstGapQuarantineRule.Apply(reports, gapDays, 90);

        // Assert
        (result.QuarantinedPeriod == "P0").ShouldBe(quarantined);
        result.Remaining.Count.ShouldBe(quarantined ? 4 : 5);
    }

    [Fact]
    public void Should_KeepTheWholeSeriesContinuous_When_ThereAreNoLargeGaps()
    {
        // Arrange
        var reports = Reports([.. Enumerable.Repeat(200, 25)]);
        var gapDays = PublicationSchedule.GapDays(reports);

        // Act
        var result = ContinuityRule.Apply(reports, gapDays);

        // Assert
        result.ShouldBe(new ContinuityCheck(true, null, null));
    }

    [Fact]
    public void Should_CutContinuityAfterTheLastLargeGap_When_EnoughPeriodsRemain()
    {
        // Arrange
        var reports = Reports([201, .. Enumerable.Repeat(90, 5), 300, .. Enumerable.Repeat(90, 19)]);
        var gapDays = PublicationSchedule.GapDays(reports);

        // Act
        var result = ContinuityRule.Apply(reports, gapDays);

        // Assert
        result.Applicable.ShouldBeTrue();
        result.ContinuousFromPeriod.ShouldBe("P7");
    }

    [Fact]
    public void Should_RejectContinuity_When_FewerThanEightPeriodsFollowTheLastLargeGap()
    {
        // Arrange
        var reports = Reports([.. Enumerable.Repeat(90, 10), 300, .. Enumerable.Repeat(90, 5)]);
        var gapDays = PublicationSchedule.GapDays(reports);

        // Act
        var result = ContinuityRule.Apply(reports, gapDays);

        // Assert
        result.Applicable.ShouldBeFalse();
        result.ContinuousFromPeriod.ShouldBeNull();
    }

    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public void Should_ApplyOffsetQuarantineOnly_When_AtLeastEightPeriodsAreDated(int periods, bool quarantined)
    {
        // Arrange
        var reports = Enumerable.Range(0, periods)
            .Select(x =>
            {
                var end = new DateOnly(2011 + x / 4, 3 * (x % 4) + 1, 1).AddMonths(3).AddDays(-1);
                return new ScheduledReport(end.AddDays(x == 0 ? 445 : 45), $"Q{x % 4 + 1} {2011 + x / 4}", end);
            })
            .ToList();

        // Act
        var result = OffsetQuarantineRule.Apply(reports);

        // Assert
        result.QuarantinedPeriods.SetEquals(quarantined ? ["Q1 2011"] : []).ShouldBeTrue();
        result.Remaining.Count.ShouldBe(quarantined ? periods - 1 : periods);
    }
}
