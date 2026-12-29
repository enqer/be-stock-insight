using System.Net;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Watchlist;

public sealed class AddToWatchlistTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_KeepSingleEntry_When_StockIsAddedTwice()
    {
        // Arrange
        var user = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        using var client = CreateClient(user);
        using var firstResponse = await client.PutAsync($"/watchlist/{ticker}", null, TestContext.Current.CancellationToken);

        // Act
        using var secondResponse = await client.PutAsync($"/watchlist/{ticker.ToLowerInvariant()}", null, TestContext.Current.CancellationToken);

        // Assert
        secondResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var watchlist = await client.GetFromJsonAsync<List<string>>("/watchlist", ApiJson, TestContext.Current.CancellationToken);
        watchlist.ShouldBe([ticker]);
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_TickerIsUnknown()
    {
        // Arrange
        var user = await SeedUserAsync();
        using var client = CreateClient(user);

        // Act
        using var response = await client.PutAsync($"/watchlist/{UniqueTicker()}", null, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(InstrumentKind.Index)]
    [InlineData(InstrumentKind.Currency)]
    public async Task Should_ReturnNotFound_When_TickerIsNotAStock(InstrumentKind kind)
    {
        // Arrange
        var user = await SeedUserAsync();
        var ticker = await SeedIndexOrCurrencyAsync(kind);
        using var client = CreateClient(user);

        // Act
        using var response = await client.PutAsync($"/watchlist/{ticker}", null, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
