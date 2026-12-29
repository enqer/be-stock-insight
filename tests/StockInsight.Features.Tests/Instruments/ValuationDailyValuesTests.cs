using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.GetInstrumentValuation;

namespace StockInsight.Features.Tests.Instruments;

public sealed class ValuationDailyValuesTests
{
    private const double Shares = 1_000_000;
    private const double Close = 20;
    private const double ZlotyPerStatementUnit = 1000;
    private static readonly DateOnly _fetchedAt = new(2026, 4, 1);
    private static readonly DateOnly _thirdQuarterPublished = new(2025, 11, 15);
    private static readonly DateOnly _fourthQuarterPublished = new(2026, 3, 20);

    private static readonly (DateOnly Period, DateOnly PublishedAt)[] _quarters =
    [
        (new DateOnly(2025, 3, 31), new DateOnly(2025, 5, 15)),
        (new DateOnly(2025, 6, 30), new DateOnly(2025, 8, 15)),
        (new DateOnly(2025, 9, 30), _thirdQuarterPublished),
        (new DateOnly(2025, 12, 31), _fourthQuarterPublished),
    ];

    [Fact]
    public void Should_ReturnPriceToEarnings_When_FourthQuarterReportIsPublished()
    {
        // Arrange
        var statements = QuartersWith(_ => new() { ["Shares"] = Shares, ["NetProfit"] = 1000 });

        // Act
        var points = GetInstrumentValuation.DailyValues(
            ValuationMultiple.PriceToEarnings, statements, [(_fourthQuarterPublished.AddDays(-1), Close), (_fourthQuarterPublished, Close)]);

        // Assert
        ValueOn(points, _fourthQuarterPublished.AddDays(-1)).ShouldBeNull();
        ValueOn(points, _fourthQuarterPublished).ShouldBe(Close * Shares / (4 * 1000 * ZlotyPerStatementUnit));
    }

    [Fact]
    public void Should_ReturnNoPriceToEarnings_When_TrailingYearIsALoss()
    {
        // Arrange
        var statements = QuartersWith(_ => new() { ["Shares"] = Shares, ["NetProfit"] = -1000 });

        // Act
        var points = GetInstrumentValuation.DailyValues(ValuationMultiple.PriceToEarnings, statements, [(_fourthQuarterPublished, Close)]);

        // Assert
        ValueOn(points, _fourthQuarterPublished).ShouldBeNull();
    }

    [Fact]
    public void Should_AddNetDebtToMarketCap_When_ValuingByEnterpriseValue()
    {
        // Arrange
        var expectedEnterpriseValue = Close * Shares + (5000 - 1000) * ZlotyPerStatementUnit;
        var statements = QuartersWith(_ => new() { ["Shares"] = Shares, ["Ebitda"] = 2000, ["LongTermBorrowings"] = 5000, ["Cash"] = 1000 });

        // Act
        var points = GetInstrumentValuation.DailyValues(ValuationMultiple.EnterpriseValueToEbitda, statements, [(_fourthQuarterPublished, Close)]);

        // Assert
        ValueOn(points, _fourthQuarterPublished).ShouldBe(expectedEnterpriseValue / (4 * 2000 * ZlotyPerStatementUnit));
    }

    [Fact]
    public void Should_ReturnDividendYieldInPercent_When_DividendsWerePaid()
    {
        // Arrange
        var statements = QuartersWith(quarter => new() { ["Shares"] = Shares, ["Dividends"] = quarter == 3 ? -2000 : 0 });

        // Act
        var points = GetInstrumentValuation.DailyValues(ValuationMultiple.DividendYield, statements, [(_fourthQuarterPublished, Close)]);

        // Assert
        ValueOn(points, _fourthQuarterPublished).ShouldBe(2000 * ZlotyPerStatementUnit / (Close * Shares) * 100);
    }

    [Fact]
    public void Should_CountSharesInPostSplitUnits_When_SharesSplitLater()
    {
        // Arrange
        var statements = QuartersWith(quarter => new() { ["Shares"] = quarter == 3 ? 10 * Shares : Shares, ["Equity"] = 1000 });

        // Act
        var points = GetInstrumentValuation.DailyValues(ValuationMultiple.PriceToBook, statements, [(_thirdQuarterPublished, Close)]);

        // Assert
        ValueOn(points, _thirdQuarterPublished).ShouldBe(Close * 10 * Shares / (1000 * ZlotyPerStatementUnit));
    }

    [Fact]
    public void Should_ReturnNoPriceToEarnings_When_AQuarterIsMissing()
    {
        // Arrange
        var firstQuarterOf2026Published = new DateOnly(2026, 3, 25);
        IReadOnlyList<Statement> statements =
        [
            .. QuartersWith(_ => new() { ["Shares"] = Shares, ["NetProfit"] = 1000 }).Where(x => x.Period.Month != 6),
            Quarter(new DateOnly(2026, 3, 31), firstQuarterOf2026Published, new() { ["Shares"] = Shares, ["NetProfit"] = 1000 }),
        ];

        // Act
        var points = GetInstrumentValuation.DailyValues(ValuationMultiple.PriceToEarnings, statements, [(firstQuarterOf2026Published, Close)]);

        // Assert
        ValueOn(points, firstQuarterOf2026Published).ShouldBeNull();
    }

    [Fact]
    public void Should_OmitSessions_When_TheyAreBeforeTheFirstReport()
    {
        // Arrange
        var firstReportPublished = _quarters[0].PublishedAt;
        var statements = QuartersWith(_ => new() { ["Shares"] = Shares, ["Equity"] = 1000 });

        // Act
        var points = GetInstrumentValuation.DailyValues(
            ValuationMultiple.PriceToBook, statements, [(firstReportPublished.AddDays(-1), Close), (firstReportPublished, Close)]);

        // Assert
        points.Select(x => x.Date).ShouldBe([firstReportPublished]);
    }

    private static Statement Quarter(DateOnly period, DateOnly publishedAt, Dictionary<string, double?> values) =>
        TestStatements.Create<StandardStatement>(values, Guid.Empty, period, _fetchedAt, publishedAt);

    private static IReadOnlyList<Statement> QuartersWith(Func<int, Dictionary<string, double?>> valuesOfQuarter) =>
        [.. _quarters.Select((x, i) => Quarter(x.Period, x.PublishedAt, valuesOfQuarter(i)))];

    private static double? ValueOn(IReadOnlyList<GetInstrumentValuation.ValuationPoint> points, DateOnly day) =>
        points.Single(x => x.Date == day).Value;
}
