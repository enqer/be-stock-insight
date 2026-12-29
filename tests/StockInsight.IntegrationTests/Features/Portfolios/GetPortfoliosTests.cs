using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Portfolios.GetPortfolios;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class GetPortfoliosTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ListOnlyOwnPortfolios_When_OtherUserHasPortfolios()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var ownPortfolioId = await SeedPortfolioAsync(owner, _ => { });
        await SeedPortfolioAsync(otherUser, _ => { });
        using var client = CreateClient(owner);

        // Act
        var portfolios = await client.GetFromJsonAsync<List<GetPortfolios.Response>>("/portfolios", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        portfolios.ShouldNotBeNull().ShouldHaveSingleItem().Id.ShouldBe(ownPortfolioId);
    }

    [Fact]
    public async Task Should_ValueEachPortfolioAtLatestClose_When_PortfoliosHoldSameStock()
    {
        // Arrange
        var monday = new DateOnly(2026, 11, 2);
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (monday, 10.0), (monday.AddDays(1), 12.5));
        var stockId = await InstrumentIdAsync(ticker);
        await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(monday, 1_000m);
            x.Buy(monday, stockId, 10m, 10m, 1m);
        });
        await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(monday, 500m);
            x.Buy(monday, stockId, 4m, 10m, 0m);
        });
        using var client = CreateClient(owner);

        // Act
        var portfolios = await client.GetFromJsonAsync<List<GetPortfolios.Response>>("/portfolios", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        portfolios.ShouldNotBeNull().Select(x => (x.Cash, x.NetDeposits, x.Value, x.Profit, x.PositionCount))
            .ShouldBe([(899m, 1_000m, (decimal?)1_024m, (decimal?)24m, 1), (460m, 500m, (decimal?)510m, (decimal?)10m, 1)]);
    }
}
