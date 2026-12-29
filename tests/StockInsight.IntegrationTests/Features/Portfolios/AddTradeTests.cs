using System.Net;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Portfolios.AddTrade;
using StockInsight.Features.Portfolios.GetPortfolio;
using StockInsight.Infrastructure.Persistence;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class AddTradeTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);

    [Fact]
    public async Task Should_BuyStock_When_TickerIsGivenInLowerCase()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker.ToLowerInvariant(), 4m, 25m, 1.50m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull();
        portfolio.Cash.ShouldBe(898.50m);
        (portfolio.Positions.ShouldHaveSingleItem().Ticker, portfolio.Positions[0].Quantity).ShouldBe((ticker, 4m));
    }

    [Fact]
    public async Task Should_AcceptTrade_When_DatedTomorrowInUtc()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        var tomorrowInUtc = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, tomorrowInUtc, ticker, 4m, 25m, 1.50m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Should_RejectWithoutRecording_When_TradeIsDatedInFuture()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        var dayAfterTomorrowInUtc = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(1)).AddDays(2);
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, dayAfterTomorrowInUtc, ticker, 4m, 25m, 1.50m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull().Positions.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(InstrumentKind.Index)]
    [InlineData(InstrumentKind.Currency)]
    public async Task Should_RejectWithoutRecording_When_TickerIsNotAStock(InstrumentKind kind)
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedIndexOrCurrencyAsync(kind);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker, 1m, 10m, 0m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull().Transactions.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_PortfolioBelongsToAnotherUser()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(otherUser);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Buy, _monday, ticker, 1m, 10m, 0m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Should_RejectSecondSale_When_SaleOfSameSharesIsCommittingConcurrently()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var stockId = await InstrumentIdAsync(ticker);
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 10m, 0m);
        });
        await using var firstSale = CreateDbContext();
        await using var firstSaleTransaction = await firstSale.Database.BeginTransactionAsync(cancellationToken);
        await firstSale.Database.ExecuteSqlAsync($"SELECT 1 FROM portfolios WHERE id = {portfolioId} FOR UPDATE", cancellationToken);
        var portfolio = await firstSale.Portfolios.Include(x => x.Transactions).SingleAsync(x => x.Id == portfolioId, cancellationToken);
        portfolio.Sell(_monday, stockId, 10m, 12m, 0m);
        await firstSale.SaveChangesAsync(cancellationToken);
        using var client = CreateClient(owner);
        var secondSale = client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/trades", new AddTrade.Request(AddTrade.Side.Sell, _monday, ticker, 10m, 12m, 0m), ApiJson, cancellationToken);
        await WaitUntilRequestWaitsForLockOrFinishesAsync(secondSale);

        // Act
        await firstSaleTransaction.CommitAsync(cancellationToken);
        using var response = await secondSale;

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private async Task WaitUntilRequestWaitsForLockOrFinishesAsync(Task request)
    {
        await using var dbContext = CreateDbContext();
        while (!request.IsCompleted && !await IsAnyQueryWaitingForLockAsync(dbContext))
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    private static async Task<bool> IsAnyQueryWaitingForLockAsync(AppDbContext dbContext) =>
        await dbContext.Database
            .SqlQueryRaw<bool>("SELECT count(*) > 0 AS \"Value\" FROM pg_stat_activity WHERE wait_event_type = 'Lock'")
            .SingleAsync(TestContext.Current.CancellationToken);
}
