using System.Net;
using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Portfolios.CreatePortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class CreatePortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_CreatePortfolioOwnedByCaller_When_NameHasSurroundingSpaces()
    {
        // Arrange
        var owner = await SeedUserAsync();
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync("/portfolios", new CreatePortfolio.Request("  Emerytura  "), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreatePortfolio.Response>(ApiJson, TestContext.Current.CancellationToken);
        await using var dbContext = CreateDbContext();
        var portfolio = await dbContext.Portfolios.SingleAsync(x => x.Id == created!.Id, TestContext.Current.CancellationToken);
        (portfolio.OwnerId, portfolio.Name).ShouldBe((owner.Id, "Emerytura"));
    }

    [Fact]
    public async Task Should_ReturnBadRequest_When_NameIsBlank()
    {
        // Arrange
        var owner = await SeedUserAsync();
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PostAsJsonAsync("/portfolios", new CreatePortfolio.Request("   "), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
