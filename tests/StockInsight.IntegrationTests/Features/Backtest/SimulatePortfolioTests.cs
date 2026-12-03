using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Aggregates.Macro.Enums;
using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.ValueObjects;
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
        await SeedAsync(dbContext =>
        {
            var betaIndex = Instrument.Index(new Ticker(MarketConstants.BetaIndexTicker), MarketConstants.BetaIndexTicker);
            var referenceRate = MacroIndicator.Create(RiskFreeRateIndicator.Country, RiskFreeRateIndicator.NbpReferenceRateCode);
            referenceRate.Describe("Stopa referencyjna NBP", MacroIndicatorKind.Rate, MacroUnit.Percent);
            dbContext.Instruments.Add(betaIndex);
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndex.Id, decisionDates[0], 1000, volume: null));
            dbContext.MacroIndicators.Add(referenceRate);
            dbContext.MacroIndicatorValues.AddRange(
                MacroIndicatorValue.Create(referenceRate.Id, firstRateDecision, firstRateDecision, 4.5),
                MacroIndicatorValue.Create(referenceRate.Id, latestRateDecision, latestRateDecision, 4.0),
                MacroIndicatorValue.Create(referenceRate.Id, latestRateDecision, latestRateDecision.AddDays(1), 3.75));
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
