using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Companies.GetCompanies;
using StockInsight.Infrastructure.Time;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Companies;

public sealed class GetCompaniesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnCompanyWithLatestClose_When_StockHasPrices()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            _ => [],
            (new DateOnly(2026, 3, 19), 19),
            (new DateOnly(2026, 3, 20), 20));
        using var client = CreateClient();

        // Act
        var companies = await client.GetFromJsonAsync<List<GetCompanies.Response>>("/companies", TestContext.Current.CancellationToken);

        // Assert
        var company = companies.ShouldNotBeNull().Single(x => x.Ticker == ticker);
        company.Name.ShouldBe(StockName(ticker));
        company.Close.ShouldBe(20);
    }

    [Fact]
    public async Task Should_ListStocksInOrdinalTickerOrderWithoutIndices_When_StocksBanksAndIndicesExist()
    {
        // Arrange
        var stockTicker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var bankTicker = await SeedStockAsync(FinancialProfile.Bank, _ => []);
        var indexTicker = UniqueTicker();
        await SeedAsync(dbContext => dbContext.Instruments.Add(Instrument.Index(new Ticker(indexTicker), indexTicker)));
        using var client = CreateClient();

        // Act
        var companies = await client.GetFromJsonAsync<List<GetCompanies.Response>>("/companies", TestContext.Current.CancellationToken);

        // Assert
        var tickers = companies.ShouldNotBeNull().Select(x => x.Ticker).ToList();
        tickers.ShouldBe(tickers.Order(StringComparer.Ordinal));
        tickers.ShouldContain(stockTicker);
        tickers.ShouldContain(bankTicker);
        tickers.ShouldNotContain(indexTicker);
    }

    [Fact]
    public async Task Should_ReturnEveryCloseOfTheYearBeforeTodayAsRecentCloses_When_StockHasOlderCloses()
    {
        // Arrange
        var today = MarketTime.Today(TimeProvider.System);
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            _ => [],
            (today.AddYears(-1).AddDays(-1), 10),
            (today.AddYears(-1).AddDays(2), 11),
            (today.AddDays(-1), 12));
        using var client = CreateClient();

        // Act
        var companies = await client.GetFromJsonAsync<List<GetCompanies.Response>>("/companies", TestContext.Current.CancellationToken);

        // Assert
        var company = companies.ShouldNotBeNull().Single(x => x.Ticker == ticker);
        company.RecentCloses.ShouldBe([11, 12]);
        (company.Close, company.PreviousClose).ShouldBe((12, 11));
    }
}
