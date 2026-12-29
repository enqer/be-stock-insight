using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.Common.Fundamentals;

namespace StockInsight.Features.Tests.Instruments;

public sealed class FundamentalSnapshotTests
{
    private const double Shares = 1_000_000;
    private const double Close = 20;
    private const double ZlotyPerStatementUnit = 1000;
    private static readonly DateOnly _fetchedAt = new(2026, 4, 1);
    private static readonly DateOnly _lastPublished = new(2026, 3, 20);

    private static readonly (DateOnly Period, DateOnly PublishedAt)[] _quarters =
    [
        (new DateOnly(2024, 3, 31), new DateOnly(2024, 5, 15)),
        (new DateOnly(2024, 6, 30), new DateOnly(2024, 8, 15)),
        (new DateOnly(2024, 9, 30), new DateOnly(2024, 11, 15)),
        (new DateOnly(2024, 12, 31), new DateOnly(2025, 3, 20)),
        (new DateOnly(2025, 3, 31), new DateOnly(2025, 5, 15)),
        (new DateOnly(2025, 6, 30), new DateOnly(2025, 8, 15)),
        (new DateOnly(2025, 9, 30), new DateOnly(2025, 11, 15)),
        (new DateOnly(2025, 12, 31), _lastPublished),
    ];

    [Fact]
    public void Should_ComputeValuationProfitabilityAndGrowth_When_TwoYearsOfQuartersArePublished()
    {
        // Arrange
        var timeline = FundamentalTimeline.ByPublicationDay(QuartersWith(_quarters, i => i < 4
            ? new() { ["Shares"] = Shares, ["NetProfit"] = 800, ["Revenue"] = 8000, ["Equity"] = 18_000 }
            : new() { ["Shares"] = Shares, ["NetProfit"] = 1000, ["Revenue"] = 10_000, ["Equity"] = 20_000 }));

        // Act
        var measures = FundamentalSnapshot.At(timeline, _lastPublished, Close);

        // Assert
        measures.MarketCap.ShouldBe(Close * Shares);
        measures.PriceToEarnings.ShouldBe(Close * Shares / (4 * 1000 * ZlotyPerStatementUnit));
        measures.PriceToSales.ShouldBe(Close * Shares / (4 * 10_000 * ZlotyPerStatementUnit));
        measures.ReturnOnEquity.ShouldBe(4 * 1000 / 20_000.0 * 100);
        measures.NetMargin.ShouldBe(4 * 1000 / (4 * 10_000.0) * 100);
        measures.RevenueGrowth.ShouldNotBeNull().ShouldBe((40_000 - 32_000) / 32_000.0 * 100, tolerance: 1e-9);
        measures.NetProfitGrowth.ShouldNotBeNull().ShouldBe((4000 - 3200) / 3200.0 * 100, tolerance: 1e-9);
    }

    [Fact]
    public void Should_HaveNoGrowthRatherThanZero_When_OnlyOneYearOfQuartersIsPublished()
    {
        // Arrange
        var timeline = FundamentalTimeline.ByPublicationDay(
            QuartersWith(_quarters[4..], _ => new() { ["Shares"] = Shares, ["NetProfit"] = 1000, ["Revenue"] = 10_000, ["Equity"] = 20_000 }));

        // Act
        var measures = FundamentalSnapshot.At(timeline, _lastPublished, Close);

        // Assert
        measures.ReturnOnEquity.ShouldBe(20);
        measures.RevenueGrowth.ShouldBeNull();
        measures.NetProfitGrowth.ShouldBeNull();
    }

    [Fact]
    public void Should_UseReportsPublishedByPriceDate_When_LatestReportIsPublishedAfterLastClose()
    {
        // Arrange
        var timeline = FundamentalTimeline.ByPublicationDay(
            QuartersWith(_quarters, i => new() { ["Shares"] = Shares, ["NetProfit"] = 100 * (i + 1), ["Revenue"] = 10_000, ["Equity"] = 20_000 }));

        // Act
        var measures = FundamentalSnapshot.At(timeline, _lastPublished.AddDays(-1), Close);

        // Assert
        measures.PriceToEarnings.ShouldBe(Close * Shares / ((400 + 500 + 600 + 700) * ZlotyPerStatementUnit));
    }

    private static IReadOnlyList<Statement> QuartersWith(
        IEnumerable<(DateOnly Period, DateOnly PublishedAt)> quarters, Func<int, Dictionary<string, double?>> valuesOfQuarter) =>
        [.. quarters.Select((x, i) => (Statement)TestStatements.Create<StandardStatement>(valuesOfQuarter(i), Guid.Empty, x.Period, _fetchedAt, x.PublishedAt))];
}
