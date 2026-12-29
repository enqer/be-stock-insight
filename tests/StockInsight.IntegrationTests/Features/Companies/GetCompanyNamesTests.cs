using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Companies.GetCompanyNames;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Companies;

public sealed class GetCompanyNamesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ListOnlyStocksWithNames_When_IndicesAndCurrenciesExist()
    {
        // Arrange
        var stockTicker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var indexTicker = await SeedIndexOrCurrencyAsync(InstrumentKind.Index);
        var currencyTicker = await SeedIndexOrCurrencyAsync(InstrumentKind.Currency);
        using var client = CreateClient();

        // Act
        var names = await client.GetFromJsonAsync<List<GetCompanyNames.Response>>("/companies/names", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        names.ShouldNotBeNull().ShouldContain(new GetCompanyNames.Response(stockTicker, StockName(stockTicker)));
        names.Select(x => x.Ticker).ShouldNotContain(indexTicker);
        names.Select(x => x.Ticker).ShouldNotContain(currencyTicker);
    }
}
