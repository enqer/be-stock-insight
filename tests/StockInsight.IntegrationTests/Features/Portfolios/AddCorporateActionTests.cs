using System.Net;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Features.Portfolios.AddCorporateAction;
using StockInsight.Features.Portfolios.GetPortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class AddCorporateActionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);
    private static readonly DateOnly _tuesday = new(2026, 11, 3);

    [Fact]
    public async Task Should_CountAsProfitAndNotAsDeposit_When_DividendIsPosted()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_monday, 50.0));
        var stockId = await InstrumentIdAsync(ticker);
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 50m, 0m);
        });
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, _tuesday, ticker, 30m, OldShares: null, NewShares: null),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var portfolio = (await client.GetFromJsonAsync<GetPortfolio.Response>(
            $"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken)).ShouldNotBeNull();
        (portfolio.Cash, portfolio.NetDeposits, portfolio.Profit).ShouldBe((530m, 1_000m, 30m));
        (portfolio.Transactions[^1].Kind, portfolio.Transactions[^1].Ticker).ShouldBe((TransactionKind.Dividend, ticker));
    }

    [Fact]
    public async Task Should_MultiplySharesAndKeepCost_When_SharesAreSplit()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_tuesday, 39.65));
        var stockId = await InstrumentIdAsync(ticker);
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 10_000m);
            x.Buy(_monday, stockId, 10m, 342m, 0m);
        });
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Split, _tuesday, ticker, Amount: null, OldShares: 1, NewShares: 10),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var portfolio = (await client.GetFromJsonAsync<GetPortfolio.Response>(
            $"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken)).ShouldNotBeNull();
        var position = portfolio.Positions.ShouldHaveSingleItem();
        (position.Quantity, position.Cost, position.Value, position.Profit).ShouldBe((100m, 3_420m, 3_965m, 545m));
        var split = portfolio.Transactions[^1];
        (split.Kind, split.SplitOldShares, split.SplitNewShares).ShouldBe((TransactionKind.Split, 1, 10));
    }

    [Fact]
    public async Task Should_RejectWithoutRecording_When_SplitHasNoShareCounts()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var stockId = await InstrumentIdAsync(ticker);
        var portfolioId = await SeedPortfolioAsync(owner, x =>
        {
            x.Deposit(_monday, 1_000m);
            x.Buy(_monday, stockId, 10m, 50m, 0m);
        });
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Split, _tuesday, ticker, Amount: null, OldShares: null, NewShares: null),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var portfolio = (await client.GetFromJsonAsync<GetPortfolio.Response>(
            $"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken)).ShouldNotBeNull();
        portfolio.Transactions.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Should_AcceptDividend_When_DatedTomorrowInUtc()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        var tomorrowInUtc = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, tomorrowInUtc, ticker, 30m, OldShares: null, NewShares: null),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Should_RejectWithoutRecording_When_DividendIsDatedInFuture()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        var dayAfterTomorrowInUtc = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(1)).AddDays(2);
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, dayAfterTomorrowInUtc, ticker, 30m, OldShares: null, NewShares: null),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var portfolio = (await client.GetFromJsonAsync<GetPortfolio.Response>(
            $"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken)).ShouldNotBeNull();
        portfolio.Transactions.Count.ShouldBe(1);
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
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, _tuesday, ticker, 30m, OldShares: null, NewShares: null),
            ApiJson,
            TestContext.Current.CancellationToken);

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
            $"/portfolios/{portfolioId}/corporate-actions",
            new AddCorporateAction.Request(AddCorporateAction.Kind.Dividend, _tuesday, ticker, 30m, OldShares: null, NewShares: null),
            ApiJson,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
