using System.Net;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Features.Portfolios.GetPortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class DeleteTransactionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);

    [Fact]
    public async Task Should_RemoveTransactionFromHistory_When_NothingDependsOnIt()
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
        var buyId = await TransactionIdAsync(client, portfolioId, TransactionKind.Buy);

        // Act
        using var response = await client.DeleteAsync($"/portfolios/{portfolioId}/transactions/{buyId}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull();
        portfolio.Cash.ShouldBe(1_000m);
        portfolio.Transactions.ShouldHaveSingleItem().Kind.ShouldBe(TransactionKind.Deposit);
    }

    [Fact]
    public async Task Should_ReturnBadRequest_When_LaterTransactionsDependOnIt()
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
        var depositId = await TransactionIdAsync(client, portfolioId, TransactionKind.Deposit);

        // Act
        using var response = await client.DeleteAsync($"/portfolios/{portfolioId}/transactions/{depositId}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_PortfolioBelongsToAnotherUser()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var ownerClient = CreateClient(owner);
        var depositId = await TransactionIdAsync(ownerClient, portfolioId, TransactionKind.Deposit);
        using var otherClient = CreateClient(otherUser);

        // Act
        using var response = await otherClient.DeleteAsync($"/portfolios/{portfolioId}/transactions/{depositId}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<Guid> TransactionIdAsync(HttpClient client, Guid portfolioId, TransactionKind kind)
    {
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        return portfolio.ShouldNotBeNull().Transactions.Single(x => x.Kind == kind).Id;
    }
}
