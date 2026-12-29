using System.Net;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Watchlist;

public sealed class RemoveFromWatchlistTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_RemoveOnlyCallersEntry_When_OtherUserWatchesSameStock()
    {
        // Arrange
        var user = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        using var client = CreateClient(user);
        using var otherClient = CreateClient(otherUser);
        (await client.PutAsync($"/watchlist/{ticker}", null, TestContext.Current.CancellationToken)).Dispose();
        (await otherClient.PutAsync($"/watchlist/{ticker}", null, TestContext.Current.CancellationToken)).Dispose();

        // Act
        using var response = await client.DeleteAsync($"/watchlist/{ticker}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var watchlist = await client.GetFromJsonAsync<List<string>>("/watchlist", ApiJson, TestContext.Current.CancellationToken);
        var otherWatchlist = await otherClient.GetFromJsonAsync<List<string>>("/watchlist", ApiJson, TestContext.Current.CancellationToken);
        watchlist.ShouldNotBeNull().ShouldBeEmpty();
        otherWatchlist.ShouldBe([ticker]);
    }

    [Fact]
    public async Task Should_ReturnNoContent_When_StockIsNotWatched()
    {
        // Arrange
        var user = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        using var client = CreateClient(user);

        // Act
        using var response = await client.DeleteAsync($"/watchlist/{ticker}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
