using System.Net;
using StockInsight.Features.Portfolios.AddCashFlow;
using StockInsight.Features.Portfolios.GetPortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class AddCashFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);

    [Fact]
    public async Task Should_AddToCash_When_DepositIsPosted()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/cash-flows", new AddCashFlow.Request(AddCashFlow.Direction.Deposit, _monday, 250.50m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull().Cash.ShouldBe(1_250.50m);
    }

    [Fact]
    public async Task Should_AcceptDeposit_When_DatedTomorrowInUtc()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        var tomorrowInUtc = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/cash-flows", new AddCashFlow.Request(AddCashFlow.Direction.Deposit, tomorrowInUtc, 250m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Should_RejectWithoutRecording_When_DepositIsDatedInFuture()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        var dayAfterTomorrowInUtc = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(1)).AddDays(2);
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/cash-flows", new AddCashFlow.Request(AddCashFlow.Direction.Deposit, dayAfterTomorrowInUtc, 250m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var portfolio = await client.GetFromJsonAsync<GetPortfolio.Response>($"/portfolios/{portfolioId}", ApiJson, TestContext.Current.CancellationToken);
        portfolio.ShouldNotBeNull().Cash.ShouldBe(1_000m);
    }

    [Fact]
    public async Task Should_ReturnBadRequest_When_WithdrawalExceedsCash()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/cash-flows", new AddCashFlow.Request(AddCashFlow.Direction.Withdrawal, _monday, 1_000.01m), ApiJson, TestContext.Current.CancellationToken);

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
        using var client = CreateClient(otherUser);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/portfolios/{portfolioId}/cash-flows", new AddCashFlow.Request(AddCashFlow.Direction.Deposit, _monday, 100m), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
