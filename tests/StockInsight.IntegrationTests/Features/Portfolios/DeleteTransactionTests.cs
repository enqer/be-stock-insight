using System.Net;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Features.Portfolios.AddTrade;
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

    [Fact]
    public async Task Should_NumberNextTransactionAfterDeletedOne_When_NewestTransactionWasDeleted()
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
        using var deletion = await client.DeleteAsync($"/portfolios/{portfolioId}/transactions/{buyId}", TestContext.Current.CancellationToken);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker, 5m, 10m, 0m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SequencesAsync(portfolioId)).ShouldBe([(1, false), (2, true), (3, false)]);
    }

    [Fact]
    public async Task Should_NotRecordAgain_When_RequestOfDeletedTransactionIsRepeated()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var stockId = await InstrumentIdAsync(ticker);
        var requestId = Guid.NewGuid();
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 10m, 0m, requestId);
        });
        using var client = CreateClient(owner);
        var buyId = await TransactionIdAsync(client, portfolioId, TransactionKind.Buy);
        using var deletion = await client.DeleteAsync($"/portfolios/{portfolioId}/transactions/{buyId}", TestContext.Current.CancellationToken);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades",
            new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker, 10m, 10m, 0m, requestId),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SequencesAsync(portfolioId)).ShouldBe([(1, false), (2, true)]);
    }

    private async Task<List<(int Sequence, bool IsDeleted)>> SequencesAsync(Guid portfolioId)
    {
        await using var dbContext = CreateDbContext();
        var transactions = await dbContext.Transactions.AsNoTracking()
            .Where(x => x.PortfolioId == portfolioId)
            .OrderBy(x => x.Sequence)
            .Select(x => new { x.Sequence, x.DeletedAt })
            .ToListAsync(TestContext.Current.CancellationToken);
        return [.. transactions.Select(x => (x.Sequence, x.DeletedAt is not null))];
    }

    private static async Task<Guid> TransactionIdAsync(HttpClient client, Guid portfolioId, TransactionKind kind)
    {
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        return portfolio.ShouldNotBeNull().Transactions.Single(x => x.Kind == kind).Id;
    }
}
