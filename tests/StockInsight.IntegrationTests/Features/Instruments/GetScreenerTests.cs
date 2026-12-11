using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetScreener;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetScreenerTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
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
    public async Task Should_ComputeValuationProfitabilityAndGrowth_When_TwoYearsOfQuartersArePublished()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_quarters, i => i < 4
                ? new() { ["Shares"] = Shares, ["NetProfit"] = 800, ["Revenue"] = 8000, ["Equity"] = 18_000 }
                : new() { ["Shares"] = Shares, ["NetProfit"] = 1000, ["Revenue"] = 10_000, ["Equity"] = 20_000 }),
            (_lastPublished, Close));

        // Act
        var row = await RowOfAsync(ticker);

        // Assert
        row.MarketCap.ShouldBe(Close * Shares);
        row.PriceToEarnings.ShouldBe(Close * Shares / (4 * 1000 * ZlotyPerStatementUnit));
        row.PriceToSales.ShouldBe(Close * Shares / (4 * 10_000 * ZlotyPerStatementUnit));
        row.ReturnOnEquity.ShouldBe(4 * 1000 / 20_000.0 * 100);
        row.NetMargin.ShouldBe(4 * 1000 / (4 * 10_000.0) * 100);
        row.RevenueGrowth.ShouldNotBeNull().ShouldBe((40_000 - 32_000) / 32_000.0 * 100, tolerance: 1e-9);
        row.NetProfitGrowth.ShouldNotBeNull().ShouldBe((4000 - 3200) / 3200.0 * 100, tolerance: 1e-9);
    }

    [Fact]
    public async Task Should_HaveNoGrowthRatherThanZero_When_OnlyOneYearOfQuartersIsPublished()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_quarters[4..], _ => new() { ["Shares"] = Shares, ["NetProfit"] = 1000, ["Revenue"] = 10_000, ["Equity"] = 20_000 }),
            (_lastPublished, Close));

        // Act
        var row = await RowOfAsync(ticker);

        // Assert
        row.ReturnOnEquity.ShouldBe(20);
        row.RevenueGrowth.ShouldBeNull();
        row.NetProfitGrowth.ShouldBeNull();
    }

    [Fact]
    public async Task Should_UseReportsPublishedByPriceDate_When_LatestReportIsPublishedAfterLastClose()
    {
        // Arrange
        var dayBeforeLastPublication = _lastPublished.AddDays(-1);
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_quarters, i => new() { ["Shares"] = Shares, ["NetProfit"] = 100 * (i + 1), ["Revenue"] = 10_000, ["Equity"] = 20_000 }),
            (dayBeforeLastPublication, Close));

        // Act
        var row = await RowOfAsync(ticker);

        // Assert
        row.PriceToEarnings.ShouldBe(Close * Shares / ((400 + 500 + 600 + 700) * ZlotyPerStatementUnit));
    }

    private static Func<Guid, IEnumerable<Statement>> QuartersWith(
        IEnumerable<(DateOnly Period, DateOnly PublishedAt)> quarters, Func<int, Dictionary<string, double?>> valuesOfQuarter) =>
        companyId => quarters.Select((x, i) => (Statement)TestStatements.Create<StandardStatement>(valuesOfQuarter(i), companyId, x.Period, _fetchedAt, x.PublishedAt));

    private async Task<GetScreener.Response> RowOfAsync(string ticker)
    {
        using var client = CreateClient();
        var rows = await client.GetFromJsonAsync<List<GetScreener.Response>>("/screener", ApiJson, TestContext.Current.CancellationToken);
        return rows.ShouldNotBeNull().Single(x => x.Ticker == ticker);
    }
}
