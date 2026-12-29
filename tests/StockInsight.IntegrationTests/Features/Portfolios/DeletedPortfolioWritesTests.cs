using System.Net;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Features.Portfolios.AddCashFlow;
using StockInsight.Features.Portfolios.AddCorporateAction;
using StockInsight.Features.Portfolios.AddTrade;
using StockInsight.Features.Portfolios.RenamePortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class DeletedPortfolioWritesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string PortfolioName = "Portfel testowy";
    private static readonly DateOnly _monday = new(2026, 11, 2);

    [Theory]
    [InlineData("cash-flow")]
    [InlineData("trade")]
    [InlineData("corporate-action")]
    [InlineData("transaction-deletion")]
    [InlineData("rename")]
    [InlineData("deletion")]
    public async Task Should_ReturnNotFoundAndChangeNothing_When_PortfolioIsDeleted(string write)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var stockId = await InstrumentIdAsync(ticker);
        var buyId = Guid.Empty;
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 10m, 0m);
            buyId = x.Transactions.Single(y => y.Kind == TransactionKind.Buy).Id;
        });
        using var client = CreateClient(owner);
        using var deletion = await client.DeleteAsync($"/portfolios/{portfolioId}", cancellationToken);
        var deletedAt = (await PortfolioAsync(portfolioId)).DeletedAt;

        // Act
        using var response = await WriteAsync(client, write, portfolioId, ticker, buyId);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var portfolio = await PortfolioAsync(portfolioId);
        (portfolio.Name, portfolio.DeletedAt, portfolio.Transactions.Count).ShouldBe((PortfolioName, deletedAt, 2));
    }

    private static Task<HttpResponseMessage> WriteAsync(HttpClient client, string write, Guid portfolioId, string ticker, Guid transactionId)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        return write switch
        {
            "cash-flow" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/cash-flows", new AddCashFlow.Request(AddCashFlow.Direction.Deposit, _monday, 100m), ApiJson, cancellationToken),
            "trade" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker, 1m, 10m, 0m), ApiJson, cancellationToken),
            "corporate-action" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/corporate-actions",
                new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, _monday, ticker, 10m, OldShares: null, NewShares: null),
                ApiJson,
                cancellationToken),
            "transaction-deletion" => client.DeleteAsync($"/portfolios/{portfolioId}/transactions/{transactionId}", cancellationToken),
            "rename" => client.PatchAsJsonAsync($"/portfolios/{portfolioId}", new RenamePortfolio.Request("Nowa nazwa"), ApiJson, cancellationToken),
            "deletion" => client.DeleteAsync($"/portfolios/{portfolioId}", cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(write), write, "unknown portfolio write"),
        };
    }

    private async Task<Portfolio> PortfolioAsync(Guid portfolioId)
    {
        await using var dbContext = CreateDbContext();
        return await dbContext.Portfolios.AsNoTracking().Include(x => x.Transactions)
            .SingleAsync(x => x.Id == portfolioId, TestContext.Current.CancellationToken);
    }
}
