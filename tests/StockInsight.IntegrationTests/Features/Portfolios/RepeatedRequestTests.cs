using System.Net;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Portfolios.AddCashFlow;
using StockInsight.Features.Portfolios.AddCorporateAction;
using StockInsight.Features.Portfolios.AddTrade;
using StockInsight.Features.Portfolios.GetPortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class RepeatedRequestTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);

    [Theory]
    [InlineData("deposit")]
    [InlineData("withdrawal")]
    [InlineData("purchase")]
    [InlineData("sale")]
    [InlineData("dividend")]
    [InlineData("split")]
    public async Task Should_RecordOnce_When_SameRequestIsSentTwice(string write)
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
        var requestId = Guid.NewGuid();
        using var client = CreateClient(owner);

        // Act
        using var first = await WriteAsync(client, write, portfolioId, ticker, requestId);
        using var repeated = await WriteAsync(client, write, portfolioId, ticker, requestId);

        // Assert
        (first.StatusCode, repeated.StatusCode).ShouldBe((HttpStatusCode.NoContent, HttpStatusCode.NoContent));
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull().Transactions.Count.ShouldBe(3);
    }

    private static Task<HttpResponseMessage> WriteAsync(HttpClient client, string write, Guid portfolioId, string ticker, Guid requestId)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        return write switch
        {
            "deposit" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/cash-flows",
                new AddCashFlow.Request(AddCashFlow.Direction.Deposit, _monday, 100m, requestId),
                ApiJson,
                cancellationToken),
            "withdrawal" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/cash-flows",
                new AddCashFlow.Request(AddCashFlow.Direction.Withdrawal, _monday, 100m, requestId),
                ApiJson,
                cancellationToken),
            "purchase" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker, 1m, 10m, 0m, requestId), ApiJson, cancellationToken),
            "sale" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Sell, _monday, ticker, 1m, 10m, 0m, requestId), ApiJson, cancellationToken),
            "dividend" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/corporate-actions",
                new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, _monday, ticker, 10m, OldShares: null, NewShares: null, requestId),
                ApiJson,
                cancellationToken),
            "split" => client.PostAsJsonAsync(
                $"/portfolios/{portfolioId}/corporate-actions",
                new AddCorporateAction.Request(AddCorporateAction.Kind.Split, _monday.AddDays(1), ticker, Amount: null, OldShares: 1, NewShares: 2, requestId),
                ApiJson,
                cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(write), write, "unknown portfolio write"),
        };
    }
}
