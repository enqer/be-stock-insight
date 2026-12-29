using StockInsight.Features.Strategy.GetStrategyRules;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Strategy;

public sealed class GetStrategyRulesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnProductionRules_When_Asked()
    {
        // Arrange
        using var client = CreateClient();

        // Act
        var rules = await client.GetFromJsonAsync<GetStrategyRules.Response>("/strategy", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        rules.ShouldBe(new GetStrategyRules.Response(
            TargetPositions: 12,
            RebalanceLowerBand: 0.75,
            RebalanceUpperBand: 1.25,
            MaxEntryPriceAgeDays: 90,
            MinCandidates: 3,
            BacktestCostBasisPoints: 39));
    }
}
