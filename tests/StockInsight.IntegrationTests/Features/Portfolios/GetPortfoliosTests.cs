using StockInsight.Features.Portfolios.GetPortfolios;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Portfolios;

public sealed class GetPortfoliosTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ListOnlyOwnPortfolios_When_OtherUserHasPortfolios()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();
        var ownPortfolioId = await SeedPortfolioAsync(owner, _ => { });
        await SeedPortfolioAsync(otherUser, _ => { });
        using var client = CreateClient(owner);

        // Act
        var portfolios = await client.GetFromJsonAsync<List<GetPortfolios.Response>>("/portfolios", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        portfolios.ShouldNotBeNull().ShouldHaveSingleItem().Id.ShouldBe(ownPortfolioId);
    }
}
