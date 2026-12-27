using System.Net;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetInstrumentFundamentals;
using StockInsight.Features.Instruments.GetScreener;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentFundamentalsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const double Shares = 1_000_000;
    private const double Close = 20;
    private const double ZlotyPerStatementUnit = 1000;
    private static readonly DateOnly _fetchedAt = new(2026, 4, 1);
    private static readonly DateOnly _lastPeriod = new(2025, 12, 31);
    private static readonly DateOnly _lastPublished = new(2026, 3, 20);

    private static readonly (DateOnly Period, DateOnly PublishedAt)[] _quarters =
    [
        (new DateOnly(2025, 3, 31), new DateOnly(2025, 5, 15)),
        (new DateOnly(2025, 6, 30), new DateOnly(2025, 8, 15)),
        (new DateOnly(2025, 9, 30), new DateOnly(2025, 11, 15)),
        (_lastPeriod, _lastPublished),
    ];

    [Fact]
    public async Task Should_ComputeKeyMeasuresAndLatestReport_When_YearOfQuartersIsPublished()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId => _quarters.Select(x => (Statement)TestStatements.Create<StandardStatement>(
                new() { ["Shares"] = Shares, ["NetProfit"] = 1000, ["Revenue"] = 10_000, ["Equity"] = 20_000 },
                companyId, x.Period, _fetchedAt, x.PublishedAt)),
            (_lastPublished, Close));
        using var client = CreateClient();

        // Act
        var fundamentals = await client.GetFromJsonAsync<GetInstrumentFundamentals.Response>(
            $"/instruments/{ticker}/fundamentals", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        fundamentals.ShouldNotBeNull();
        fundamentals.PriceDate.ShouldBe(_lastPublished);
        fundamentals.MarketCap.ShouldBe(Close * Shares);
        fundamentals.PriceToEarnings.ShouldBe(Close * Shares / (4 * 1000 * ZlotyPerStatementUnit));
        fundamentals.PriceToBook.ShouldBe(Close * Shares / (20_000 * ZlotyPerStatementUnit));
        fundamentals.ReturnOnEquity.ShouldBe(4 * 1000 / 20_000.0 * 100);
        fundamentals.LatestReportPeriod.ShouldBe(_lastPeriod);
    }

    [Fact]
    public async Task Should_MatchScreenerRow_When_ScreenerAndCardShowSameCompany()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId => _quarters.Select((x, i) => (Statement)TestStatements.Create<StandardStatement>(
                new() { ["Shares"] = Shares, ["NetProfit"] = 700 + 100 * i, ["Revenue"] = 9_000 + 500 * i, ["Equity"] = 18_000 + 1000 * i },
                companyId, x.Period, _fetchedAt, x.PublishedAt)),
            (_lastPublished, Close));
        using var client = CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var rows = await client.GetFromJsonAsync<List<GetScreener.Response>>("/screener", ApiJson, cancellationToken);
        var fundamentals = await client.GetFromJsonAsync<GetInstrumentFundamentals.Response>($"/instruments/{ticker}/fundamentals", ApiJson, cancellationToken);

        // Assert
        var row = rows.ShouldNotBeNull().Single(x => x.Ticker == ticker);
        fundamentals.ShouldNotBeNull();
        (fundamentals.MarketCap, fundamentals.PriceToEarnings, fundamentals.PriceToBook, fundamentals.DividendYield, fundamentals.ReturnOnEquity)
            .ShouldBe((row.MarketCap, row.PriceToEarnings, row.PriceToBook, row.DividendYield, row.ReturnOnEquity));
        fundamentals.PriceToEarnings.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_MatchScreenerRow_When_CompanyIsBank()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Bank,
            companyId => _quarters.Select(x => (Statement)TestStatements.Create<BankStatement>(
                new() { ["Shares"] = Shares, ["NetProfit"] = 900, ["Equity"] = 20_000 },
                companyId, x.Period, _fetchedAt, x.PublishedAt)),
            (_lastPublished, Close));
        using var client = CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var rows = await client.GetFromJsonAsync<List<GetScreener.Response>>("/screener", ApiJson, cancellationToken);
        var fundamentals = await client.GetFromJsonAsync<GetInstrumentFundamentals.Response>($"/instruments/{ticker}/fundamentals", ApiJson, cancellationToken);

        // Assert
        var row = rows.ShouldNotBeNull().Single(x => x.Ticker == ticker);
        fundamentals.ShouldNotBeNull();
        (fundamentals.MarketCap, fundamentals.PriceToBook, fundamentals.ReturnOnEquity).ShouldBe((row.MarketCap, row.PriceToBook, row.ReturnOnEquity));
        fundamentals.PriceToBook.ShouldNotBeNull().ShouldBe(1, tolerance: 1e-12);
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_TickerIsUnknown()
    {
        // Arrange
        using var client = CreateClient();

        // Act
        var response = await client.GetAsync($"/instruments/{UniqueTicker()}/fundamentals", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
