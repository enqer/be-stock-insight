using System.Net;
using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Portfolios.GetPortfolios;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class DeletePortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 2);

    [Fact]
    public async Task Should_HidePortfolioButKeepItsHistory_When_OwnerDeletesIt()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, 1_000m));
        using var client = CreateClient(owner);

        // Act
        using var response = await client.DeleteAsync($"/portfolios/{portfolioId}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var portfolios = await client.GetFromJsonAsync<List<GetPortfolios.Response>>("/portfolios", ApiJson, TestContext.Current.CancellationToken);
        portfolios.ShouldNotBeNull().ShouldBeEmpty();
        using var detail = await client.GetAsync($"/portfolios/{portfolioId}", TestContext.Current.CancellationToken);
        detail.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await using var dbContext = CreateDbContext();
        var deleted = await dbContext.Portfolios.Include(x => x.Transactions).SingleAsync(x => x.Id == portfolioId, TestContext.Current.CancellationToken);
        deleted.DeletedAt.ShouldNotBeNull();
        deleted.DeletedById.ShouldBe(owner.Id);
        deleted.Transactions.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_PortfolioBelongsToAnotherUser()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, _ => { });
        using var client = CreateClient(otherUser);

        // Act
        using var response = await client.DeleteAsync($"/portfolios/{portfolioId}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
