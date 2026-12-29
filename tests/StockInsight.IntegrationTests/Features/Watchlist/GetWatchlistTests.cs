using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Watchlist;

public sealed class GetWatchlistTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ListOnlyOwnStocksInOrderOfAdding_When_OtherUserAlsoWatchesStocks()
    {
        // Arrange
        var user = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var first = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var second = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var otherUsersStock = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        using var client = CreateClient(user);
        using var otherClient = CreateClient(otherUser);
        (await client.PutAsync($"/watchlist/{second}", null, TestContext.Current.CancellationToken)).Dispose();
        (await client.PutAsync($"/watchlist/{first}", null, TestContext.Current.CancellationToken)).Dispose();
        (await otherClient.PutAsync($"/watchlist/{otherUsersStock}", null, TestContext.Current.CancellationToken)).Dispose();

        // Act
        var watchlist = await client.GetFromJsonAsync<List<string>>("/watchlist", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        watchlist.ShouldBe([second, first]);
    }
}
