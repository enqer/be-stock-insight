using System.Net;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Features.Portfolios.RenamePortfolio;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class RenamePortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_SaveTrimmedName_When_NewNameHasSurroundingSpaces()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, _ => { });
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PatchAsJsonAsync(
            $"/portfolios/{portfolioId}", new RenamePortfolio.Request("  IKE  "), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await using var dbContext = CreateDbContext();
        var portfolio = await dbContext.Portfolios.SingleAsync(x => x.Id == portfolioId, TestContext.Current.CancellationToken);
        portfolio.Name.ShouldBe("IKE");
        (portfolio.CreatedById, portfolio.UpdatedById).ShouldBe((User.SystemId, owner.Id));
    }

    [Fact]
    public async Task Should_ReturnBadRequest_When_NameIsBlank()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, _ => { });
        using var client = CreateClient(owner);

        // Act
        using var response = await client.PatchAsJsonAsync(
            $"/portfolios/{portfolioId}", new RenamePortfolio.Request(" "), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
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
        using var response = await client.PatchAsJsonAsync(
            $"/portfolios/{portfolioId}", new RenamePortfolio.Request("Cudzy"), ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
