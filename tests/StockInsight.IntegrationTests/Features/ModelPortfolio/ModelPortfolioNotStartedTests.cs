using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Portfolios.GetModelPortfolio;
using StockInsight.Infrastructure.Time;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.ModelPortfolio;

public sealed class ModelPortfolioNotStartedTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_SayWhatJobWillStartWith_When_SystemPortfolioDoesNotExistYet()
    {
        // Arrange
        var today = MarketTime.Today(TimeProvider.System);
        var latestClosedSession = today.AddDays(-1);
        await SeedStockAsync(FinancialProfile.Standard, _ => [], (latestClosedSession, 10.0), (today, 11.0));
        using var client = CreateClient();

        // Act
        var model = await client.GetFromJsonAsync<GetModelPortfolio.Response>("/model-portfolio", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        Assert.SkipWhen(MarketTime.Today(TimeProvider.System) != today, "the Warsaw day changed while the test ran");
        model.ShouldNotBeNull();
        (model.Summary, model.Positions.Count, model.Curve.Count, model.StartingCapital).ShouldBe(((GetModelPortfolio.Summary?)null, 0, 0, 100_000m));
        (model.StartDecisionDate, model.NextDecisionDate, model.NextDecisionPending).ShouldBe(((DateOnly?)latestClosedSession, latestClosedSession, true));
    }
}
