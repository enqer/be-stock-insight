using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Features.Backtest.SimulatePortfolio;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Time;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Backtest;

public sealed class SimulatePortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnCurvesUpToTodayAndLatestRiskFreeRate_When_NoCompanyQualifies()
    {
        // Arrange
        var decisionDates = BacktestCalendar.UpTo(MarketTime.Today(TimeProvider.System));
        var firstRateDecision = decisionDates[0];
        var latestRateDecision = decisionDates[^1];
        var (betaIndexId, referenceRateId) = await EnsureBetaIndexAndReferenceRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndexId, decisionDates[0], 1000, volume: null));
            dbContext.MacroIndicatorValues.AddRange(
                MacroIndicatorValue.Create(referenceRateId, firstRateDecision, firstRateDecision, 4.5),
                MacroIndicatorValue.Create(referenceRateId, latestRateDecision, latestRateDecision, 4.0),
                MacroIndicatorValue.Create(referenceRateId, latestRateDecision, latestRateDecision.AddDays(1), 3.75));
        });
        using var client = CreateClient();

        // Act
        var backtest = await client.GetFromJsonAsync<SimulatePortfolio.Response>("/backtest", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        backtest.ShouldNotBeNull();
        backtest.BenchmarkCurve.Select(x => x.Date).ShouldBe(decisionDates);
        backtest.PortfolioCurve.Count.ShouldBe(decisionDates.Count + 1);
        backtest.Trades.ShouldBeEmpty();
        backtest.RiskFreeRate.ShouldBe(new SimulatePortfolio.LatestRiskFreeRate(
            RiskFreeRateIndicator.NbpReferenceRateCode, "Stopa referencyjna NBP", latestRateDecision, 3.75));
    }
}
