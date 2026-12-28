using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.DecisionRuns;
using StockInsight.Domain.Aggregates.DecisionRuns.Models;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Features.Portfolios.GetModelPortfolio;
using StockInsight.Features.Portfolios.GetModelPortfolioDecisions;
using StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.ModelPortfolio;

public sealed class ModelPortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _firstDecision = new(2025, 2, 15);
    private static readonly DateOnly _firstSession = new(2025, 2, 17);
    private static readonly DateOnly _secondDecision = new(2025, 5, 15);
    private static readonly DateOnly _lastSession = new(2025, 6, 30);
    private static readonly DateOnly _thirdDecision = new(2025, 8, 15);
    private static readonly DateOnly _thirdSession = new(2025, 8, 18);
    private static Task<(string Kept, string Sold, string ToppedUp, string Bought)>? _scenario;

    [Fact]
    public async Task Should_ValuePositionsWithWeightsHoldingDatesAndCurveAgainstBenchmark_When_SystemPortfolioHasTraded()
    {
        // Arrange
        var (kept, _, toppedUp, bought) = await (_scenario ??= SeedScenarioAsync());
        using var client = CreateClient();

        // Act
        var model = await client.GetFromJsonAsync<GetModelPortfolio.Response>("/model-portfolio", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        model.ShouldNotBeNull();
        var summary = model.Summary.ShouldNotBeNull();
        (summary.StartedOn, summary.StartingCapital, summary.Cash, summary.Value).ShouldBe((_firstDecision, 10_000m, 750m, (decimal?)10_950m));
        (summary.LastDecisionDate, summary.LastExecutedOn, model.NextDecisionDate, model.NextDecisionPending)
            .ShouldBe(((DateOnly?)_thirdDecision, (DateOnly?)_thirdSession, new DateOnly(2025, 9, 15), true));
        summary.Return.ShouldNotBeNull().ShouldBe(0.095, tolerance: 1e-9);
        summary.BenchmarkReturn.ShouldNotBeNull().ShouldBe(0.10, tolerance: 1e-9);
        model.Positions.Select(x => (x.Ticker, x.Quantity, x.HeldSince, x.Cost, x.Value, x.Profit)).ShouldBe(
        [
            (kept, 35m, _firstSession, 3_500m, (decimal?)4_200m, (decimal?)700m),
            (toppedUp, 100m, _firstSession, 1_000m, (decimal?)1_000m, (decimal?)0m),
            (bought, 200m, _secondDecision, 4_000m, (decimal?)5_000m, (decimal?)1_000m),
        ],
        ignoreOrder: true);
        model.Positions.Select(x => (x.Ticker, Math.Round(x.Weight!.Value, 9))).ShouldBe(
            [(kept, Math.Round(4_200.0 / 10_950, 9)), (toppedUp, Math.Round(1_000.0 / 10_950, 9)), (bought, Math.Round(5_000.0 / 10_950, 9))],
            ignoreOrder: true);
        model.Curve.Select(x => x.Date).ShouldBe([_firstSession, _secondDecision, _lastSession]);
        model.Curve.Select(x => x.Portfolio).ShouldBe([100, 96, 109.5], tolerance: 1e-9);
        model.Curve.Select(x => x.Benchmark).ShouldBe([100, 105, 110], tolerance: 1e-9);
    }

    [Fact]
    public async Task Should_ExplainEveryTradeByPurposeVerdictRankAndResult_When_SystemPortfolioHasDecisionRuns()
    {
        // Arrange
        var (kept, sold, toppedUp, bought) = await (_scenario ??= SeedScenarioAsync());
        using var client = CreateClient();

        // Act
        var runs = await client.GetFromJsonAsync<List<GetModelPortfolioDecisions.Response>>(
            "/model-portfolio/decisions", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        runs.ShouldNotBeNull().Select(x => (x.DecisionDate, x.ExecutedOn)).ShouldBe(
            [(_thirdDecision, _thirdSession), (_secondDecision, _secondDecision), (_firstDecision, _firstSession)]);
        (runs[0].Trades.Count, runs[0].Ranking.Count, runs[0].NoRankingReason).ShouldBe((0, 0, (NoRankingReason?)NoRankingReason.TooFewCandidates));
        var second = runs[1];
        second.Trades.Select(x => (x.Ticker, x.Purpose, x.Reason, x.RankPosition, x.RealizedProfit)).ShouldBe(
        [
            (sold, TradePurpose.Exit, (GateReason?)GateReason.RoicNotAboveWacc, (int?)null, (decimal?)-800m),
            (kept, TradePurpose.Trim, GateReason.Passed, null, 50m),
            (toppedUp, TradePurpose.TopUp, GateReason.Passed, null, null),
            (bought, TradePurpose.Entry, GateReason.Passed, 1, null),
        ]);
        second.Trades.Take(2).Select(x => x.RealizedReturn!.Value).ShouldBe([-0.2, 0.1], tolerance: 1e-9);
        second.Verdicts.Select(x => (x.Reason, x.Count)).ShouldBe([(GateReason.Passed, 3), (GateReason.RoicNotAboveWacc, 1)]);
        (second.Ranking.Select(x => (x.Position, x.Ticker)).Single(), second.NoRankingReason).ShouldBe(((1, bought), (NoRankingReason?)null));
        runs[2].Trades.Select(x => x.Purpose).ShouldAllBe(x => x == TradePurpose.Entry);
        runs[2].Trades.Select(x => x.Ticker).ShouldBe(new[] { kept, sold, toppedUp }.Order(StringComparer.Ordinal));
    }

    private async Task<(string Kept, string Sold, string ToppedUp, string Bought)> SeedScenarioAsync()
    {
        var kept = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_firstSession, 100.0), (_secondDecision, 110.0), (_lastSession, 120.0));
        var sold = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_firstSession, 50.0), (_secondDecision, 40.0));
        var toppedUp = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_firstSession, 10.0), (_secondDecision, 10.0), (_lastSession, 10.0));
        var bought = await SeedStockAsync(FinancialProfile.Standard, _ => [], (_secondDecision, 20.0), (_lastSession, 25.0));
        var (keptId, soldId, toppedUpId, boughtId) =
            (await InstrumentIdAsync(kept), await InstrumentIdAsync(sold), await InstrumentIdAsync(toppedUp), await InstrumentIdAsync(bought));
        var (betaIndexId, _) = await EnsureBetaIndexAndRiskFreeRateAsync();

        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_firstDecision, 10_000m);
        portfolio.Buy(_firstSession, keptId, 40m, 100m, 0m);
        portfolio.Buy(_firstSession, soldId, 80m, 50m, 0m);
        portfolio.Buy(_firstSession, toppedUpId, 50m, 10m, 0m);
        portfolio.Sell(_secondDecision, soldId, 80m, 40m, 0m);
        portfolio.Sell(_secondDecision, keptId, 5m, 110m, 0m);
        portfolio.Buy(_secondDecision, toppedUpId, 50m, 10m, 0m);
        portfolio.Buy(_secondDecision, boughtId, 200m, 20m, 0m);

        var firstRun = DecisionRun.Record(
            portfolio.Id,
            _firstDecision,
            _firstSession,
            [
                new VerdictInput(keptId, nameof(GateReason.Passed), null),
                new VerdictInput(soldId, nameof(GateReason.Passed), null),
                new VerdictInput(toppedUpId, nameof(GateReason.Passed), null),
                new VerdictInput(boughtId, nameof(GateReason.Direction), null),
            ],
            [new RankingInput(keptId, 0.9, 0.9, 0.9, 0.9), new RankingInput(soldId, 0.8, 0.8, 0.8, 0.8), new RankingInput(toppedUpId, 0.7, 0.7, 0.7, 0.7)]);
        var secondRun = DecisionRun.Record(
            portfolio.Id,
            _secondDecision,
            _secondDecision,
            [
                new VerdictInput(keptId, nameof(GateReason.Passed), null),
                new VerdictInput(soldId, nameof(GateReason.RoicNotAboveWacc), null),
                new VerdictInput(toppedUpId, nameof(GateReason.Passed), null),
                new VerdictInput(boughtId, nameof(GateReason.Passed), null),
            ],
            [new RankingInput(boughtId, 0.95, 0.95, 0.95, 0.95)]);
        var thirdRun = DecisionRun.Record(
            portfolio.Id,
            _thirdDecision,
            _thirdSession,
            [
                new VerdictInput(keptId, nameof(GateReason.Passed), null),
                new VerdictInput(toppedUpId, nameof(GateReason.Passed), null),
                new VerdictInput(boughtId, nameof(GateReason.Passed), null),
            ],
            []);

        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.AddRange(
                DailyPrice.Create(betaIndexId, _firstSession, 1_000, volume: null),
                DailyPrice.Create(betaIndexId, _secondDecision, 1_050, volume: null),
                DailyPrice.Create(betaIndexId, _lastSession, 1_100, volume: null));
            dbContext.Portfolios.Add(portfolio);
            dbContext.DecisionRuns.AddRange(firstRun, secondRun, thirdRun);
        });
        return (kept, sold, toppedUp, bought);
    }
}
