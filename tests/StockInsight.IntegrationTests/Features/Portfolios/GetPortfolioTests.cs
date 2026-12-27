using System.Net;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Portfolios.GetPortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class GetPortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);
    private static readonly DateOnly _tuesday = new(2026, 11, 3);

    [Fact]
    public async Task Should_ValueHoldingsAtLatestClose_When_PortfolioHoldsAStock()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_monday, 10.0), (_tuesday, 12.5));
        var stockId = await InstrumentIdAsync(ticker);
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 10m, 1m);
        });
        using var client = CreateClient(owner);

        // Act
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        portfolio.ShouldNotBeNull();
        portfolio.Cash.ShouldBe(899m);
        portfolio.NetDeposits.ShouldBe(1_000m);
        var position = portfolio.Positions.ShouldHaveSingleItem();
        (position.Ticker, position.Quantity, position.PriceDate, position.Close, position.Value).ShouldBe((ticker, 10m, (DateOnly?)_tuesday, (decimal?)12.5m, (decimal?)125m));
        (position.Cost, position.Profit).ShouldBe((101m, (decimal?)24m));
        portfolio.Value.ShouldBe(1_024m);
        portfolio.Profit.ShouldBe(24m);
        portfolio.Transactions.Select(x => x.Ticker).ShouldBe([null, ticker], ignoreOrder: true);
    }

    [Fact]
    public async Task Should_HaveNoValueRatherThanPartialOne_When_HeldStockHasNoPrice()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var stockId = await InstrumentIdAsync(ticker);
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 10m, 0m);
        });
        using var client = CreateClient(owner);

        // Act
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        portfolio.ShouldNotBeNull();
        portfolio.Positions.ShouldHaveSingleItem().Value.ShouldBeNull();
        portfolio.Value.ShouldBeNull();
        portfolio.Profit.ShouldBeNull();
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_PortfolioBelongsToAnotherUser()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(otherUser);

        // Act
        using var response = await client.GetAsync($"/portfolios/{portfolioId}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
