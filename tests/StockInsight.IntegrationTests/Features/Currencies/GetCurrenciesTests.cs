using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Currencies.GetCurrencies;
using StockInsight.Infrastructure.Time;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Currencies;

public sealed class GetCurrenciesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnLatestAndPreviousRateWithRatesOfTheLastYear_When_CurrencyHasOlderRates()
    {
        // Arrange
        var today = MarketTime.Today(TimeProvider.System);
        var code = UniqueCode("C");
        var currency = Instrument.Currency(new Ticker(code + "PLN"), "waluta testowa");
        await SeedAsync(dbContext =>
        {
            dbContext.Instruments.Add(currency);
            dbContext.DailyPrices.AddRange(
                DailyPrice.Create(currency.Id, today.AddYears(-1).AddDays(-1), 4.10, volume: null),
                DailyPrice.Create(currency.Id, today.AddDays(-200), 4.20, volume: null),
                DailyPrice.Create(currency.Id, today.AddDays(-1), 4.30, volume: null));
        });

        // Act
        var currencies = await GetCurrenciesAsync();

        // Assert
        var returned = currencies.Single(x => x.Ticker == currency.Ticker.Symbol);
        returned.Code.ShouldBe(code);
        returned.Name.ShouldBe("waluta testowa");
        returned.Date.ShouldBe(today.AddDays(-1));
        returned.Rate.ShouldBe(4.30);
        returned.PreviousRate.ShouldBe(4.20);
        returned.RecentRates.ShouldBe([4.20, 4.30]);
    }

    [Fact]
    public async Task Should_ListOnlyCurrencies_When_StocksAlsoHavePrices()
    {
        // Arrange
        var stockTicker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (new DateOnly(2026, 3, 20), 20));

        // Act
        var currencies = await GetCurrenciesAsync();

        // Assert
        currencies.Select(x => x.Ticker).ShouldNotContain(stockTicker);
    }

    private async Task<List<GetCurrencies.Response>> GetCurrenciesAsync()
    {
        using var client = CreateClient();
        var currencies = await client.GetFromJsonAsync<List<GetCurrencies.Response>>("/currencies", ApiJson, TestContext.Current.CancellationToken);
        return currencies.ShouldNotBeNull();
    }
}
