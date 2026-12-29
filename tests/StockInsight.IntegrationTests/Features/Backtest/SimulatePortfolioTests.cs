using System.Net;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Backtest.SimulatePortfolio;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Time;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Backtest;

[Collection(nameof(ModelPortfolioCollection))]
public sealed class SimulatePortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _fetchedAt = new(2025, 9, 1);

    [Fact]
    public async Task Should_ReturnThesisRangeCurvesAndLatestRiskFreeRate_When_NoCompanyQualifies()
    {
        // Arrange
        var decisionDates = BacktestCalendar.Monthly(BacktestCalendar.EarliestStart, BacktestCalendar.ProductionEnd);
        var firstRateDecision = decisionDates[0];
        var latestRateDecision = BacktestCalendar.QuarterlyUpTo(MarketTime.Today(TimeProvider.System))[^1];
        var (betaIndexId, riskFreeRateId) = await EnsureBetaIndexAndRiskFreeRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndexId, decisionDates[0], 1000, volume: null));
            dbContext.MacroIndicatorValues.AddRange(
                MacroIndicatorValue.Create(riskFreeRateId, firstRateDecision, firstRateDecision, 4.5),
                MacroIndicatorValue.Create(riskFreeRateId, latestRateDecision, latestRateDecision, 4.0),
                MacroIndicatorValue.Create(riskFreeRateId, latestRateDecision, latestRateDecision.AddDays(1), 3.75));
        });
        using var client = CreateClient();

        // Act
        var backtest = await client.GetFromJsonAsync<SimulatePortfolio.Response>("/backtest", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        backtest.ShouldNotBeNull();
        backtest.Curve.Select(x => x.Date).ShouldBe(decisionDates);
        backtest.Trades.ShouldBeEmpty();
        backtest.RiskFreeRate.ShouldBe(new SimulatePortfolio.LatestRiskFreeRate(
            RiskFreeRateIndicator.TenYearBondYieldCode, "Rentowność obligacji skarbowych 10-letnich", latestRateDecision, 3.75));
        (backtest.From, backtest.To, backtest.EarliestFrom, backtest.DefaultTo)
            .ShouldBe((BacktestCalendar.EarliestStart, BacktestCalendar.ProductionEnd, BacktestCalendar.EarliestStart, BacktestCalendar.ProductionEnd));
    }

    [Fact]
    public async Task Should_StartOnChosenDayAndDecideMonthly_When_RangeIsGiven()
    {
        // Arrange
        var start = new DateOnly(2019, 3, 4);
        var (betaIndexId, riskFreeRateId) = await EnsureBetaIndexAndRiskFreeRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndexId, start, 1000, volume: null));
            dbContext.MacroIndicatorValues.Add(MacroIndicatorValue.Create(riskFreeRateId, start, start, 1.5));
        });
        using var client = CreateClient();

        // Act
        var backtest = await client.GetFromJsonAsync<SimulatePortfolio.Response>(
            "/backtest?from=2019-03-04&to=2019-11-14", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        backtest.ShouldNotBeNull();
        backtest.Curve.Select(x => x.Date).ShouldBe(
        [
            start, new DateOnly(2019, 4, 4), new DateOnly(2019, 5, 4), new DateOnly(2019, 6, 4), new DateOnly(2019, 7, 4),
            new DateOnly(2019, 8, 4), new DateOnly(2019, 9, 4), new DateOnly(2019, 10, 4), new DateOnly(2019, 11, 4),
        ]);
        (backtest.From, backtest.To, backtest.Start.Date).ShouldBe((start, new DateOnly(2019, 11, 14), start));
        backtest.Start.Purchases.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("from=2011-12-31")]
    [InlineData("to=2099-01-01")]
    [InlineData("from=2019-05-16&to=2019-06-10")]
    [InlineData("from=2019-08-15&to=2019-05-15")]
    [InlineData("from=2020-01-01&to=2018-06-01")]
    public async Task Should_RejectRange_When_StartIsTooEarlyEndIsInFutureOrNoDecisionFollowsStart(string query)
    {
        // Arrange
        using var client = CreateClient();

        // Act
        var response = await client.GetAsync($"/backtest?{query}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Should_LoadUniverseAgain_When_StatementsArriveBetweenRequests()
    {
        // Arrange
        var marketDay = new DateOnly(2010, 1, 7);
        var (betaIndexId, riskFreeRateId) = await EnsureBetaIndexAndRiskFreeRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndexId, marketDay, 1000, volume: null));
            dbContext.MacroIndicatorValues.Add(MacroIndicatorValue.Create(riskFreeRateId, marketDay, marketDay, 5.0));
        });
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        using var client = CreateClient();
        const string rangeAfterTheNewCompanyPublishes = "/backtest?from=2019-03-04&to=2019-11-14";
        var before = await client.GetFromJsonAsync<SimulatePortfolio.Response>(rangeAfterTheNewCompanyPublishes, ApiJson, TestContext.Current.CancellationToken);
        var publicationDates = Enumerable.Range(0, 12).Select(i => new DateOnly(2016, 3, 31).AddMonths(3 * i).AddDays(45)).ToList();
        await AddStatementsAsync(
            ticker,
            companyId => publicationDates.Select(x => (Statement)TestStatements.Create<StandardStatement>(
                new() { ["Shares"] = 1_000_000 }, companyId, x.AddDays(-45), _fetchedAt, x)));

        // Act
        var after = await client.GetFromJsonAsync<SimulatePortfolio.Response>(rangeAfterTheNewCompanyPublishes, ApiJson, TestContext.Current.CancellationToken);

        // Assert
        after.ShouldNotBeNull().Start.Verdicts.Sum(x => x.Count).ShouldBe(before.ShouldNotBeNull().Start.Verdicts.Sum(x => x.Count) + 1);
    }
}
