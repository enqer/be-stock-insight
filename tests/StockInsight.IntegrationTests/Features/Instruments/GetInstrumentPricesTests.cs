using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Instruments.GetInstrumentPrices;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentPricesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnEveryCloseOldestFirst_When_PricesWereSavedOutOfOrder()
    {
        // Arrange
        var first = new DateOnly(2026, 3, 18);
        var second = new DateOnly(2026, 3, 19);
        var third = new DateOnly(2026, 3, 20);
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (second, 11), (third, 12), (first, 10));
        using var client = CreateClient();

        // Act
        var prices = await client.GetFromJsonAsync<List<GetInstrumentPrices.Response>>(
            $"/instruments/{ticker}/prices", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        prices.ShouldNotBeNull();
        prices.Select(x => (x.Date, x.Close)).ShouldBe([(first, 10.0), (second, 11.0), (third, 12.0)]);
    }
}
