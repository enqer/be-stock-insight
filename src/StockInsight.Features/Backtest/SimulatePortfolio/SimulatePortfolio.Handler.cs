using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Algorithm.Backtest.Enums;
using StockInsight.Domain.Algorithm.Backtest.Models;
using StockInsight.Domain.Algorithm.Backtest.Performance;
using StockInsight.Domain.Algorithm.Backtest.Performance.Models;
using StockInsight.Domain.Algorithm.Decisions.Gate;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Algorithm.Strategy;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Domain.Algorithm.Strategy.Steps;
using StockInsight.Features.Backtest.SimulatePortfolio.Models;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Decisions.Common;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Backtest.SimulatePortfolio;

public static partial class SimulatePortfolio
{
    public sealed record Result(
        SimulationResult Portfolio,
        IReadOnlyList<CurvePoint> BenchmarkCurve,
        PerformanceStatistics PortfolioStatistics,
        PerformanceStatistics BenchmarkStatistics,
        LatestRiskFreeRate RiskFreeRate);

    public sealed record LatestRiskFreeRate(string Code, string? Name, DateOnly Period, double Value);

    internal sealed class Handler(DecisionUniverseLoader loader, ISqlRepository sql, IMemoryCache cache, TimeProvider time) : IHandler
    {
        private static readonly TimeSpan _universeCachedFor = TimeSpan.FromDays(1);

        public async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
        {
            var today = MarketTime.Today(time);
            var start = from ?? BacktestCalendar.EarliestStart;
            var end = to ?? BacktestCalendar.ProductionEnd;
            if (start < BacktestCalendar.EarliestStart)
            {
                return TypedResults.Problem(
                    $"from {start:yyyy-MM-dd} is before the earliest backtest start {BacktestCalendar.EarliestStart:yyyy-MM-dd}",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (end > today)
            {
                return TypedResults.Problem($"to {end:yyyy-MM-dd} is in the future", statusCode: StatusCodes.Status400BadRequest);
            }

            var dates = BacktestCalendar.Monthly(start, end);
            if (dates.Count < 2)
            {
                return TypedResults.Problem(
                    $"no decision date after {start:yyyy-MM-dd} up to {end:yyyy-MM-dd}", statusCode: StatusCodes.Status400BadRequest);
            }

            var riskFreeRateCode = RiskFreeRateIndicator.TenYearBondYieldCode;
            var universe = await CachedUniverseAsync(riskFreeRateCode, cancellationToken);
            var result = await SimulateAsync(universe, riskFreeRateCode, dates, cancellationToken);
            var nameByTicker = (await sql.QueryAsync<StockNameRow>(StockNameRow.Sql, new { InstrumentKind = InstrumentKind.Stock }, cancellationToken))
                .ToDictionary(x => x.Ticker, x => x.Name, StringComparer.Ordinal);
            var startDecision = StartDecisionOf(universe, start, result.Portfolio);

            return TypedResults.Ok(new Response(
                result.PortfolioStatistics,
                result.BenchmarkStatistics,
                CurveOf(result.Portfolio.Curve, result.BenchmarkCurve),
                [.. result.Portfolio.Trades.Select(x => TradeEntryOf(x, nameByTicker))],
                result.Portfolio.Buys,
                result.Portfolio.Sells,
                result.Portfolio.Reentries,
                result.Portfolio.Turnover,
                result.RiskFreeRate,
                start,
                end,
                BacktestCalendar.EarliestStart,
                BacktestCalendar.ProductionEnd,
                StartEntryOf(startDecision, nameByTicker)));
        }

        internal static List<ValuePoint> CurveOf(IReadOnlyList<CurvePoint> portfolioCurve, IReadOnlyList<CurvePoint> benchmarkCurve)
        {
            var portfolioAfterTradingOn = portfolioCurve.GroupBy(x => x.Date).ToDictionary(x => x.Key, x => x.Last());
            return
            [
                .. benchmarkCurve.Select(x =>
                {
                    var portfolio = portfolioAfterTradingOn[x.Date];
                    return new ValuePoint(x.Date, portfolio.Value, x.Value, portfolio.PositionCount);
                }),
            ];
        }

        internal static StartEntry StartEntryOf(StartDecision startDecision, IReadOnlyDictionary<string, string> nameByTicker) =>
            new(
                startDecision.Date,
                startDecision.Verdicts,
                [
                    .. startDecision.Ranking.Select(x => new RankingEntry(
                        x.Ticker, nameByTicker[x.Ticker], x.Score, x.HeadroomPercentile, x.RoiicPercentile, x.CashConversionPercentile)),
                ],
                [.. startDecision.Purchases.Select(x => TradeEntryOf(x, nameByTicker))]);

        internal static TradeEntry TradeEntryOf(Trade trade, IReadOnlyDictionary<string, string> nameByTicker) =>
            new(trade.Date, trade.Side, trade.Ticker, nameByTicker[trade.Ticker], trade.Price);

        public async Task<Result> SimulateAsync(string riskFreeRateCode, IReadOnlyList<DateOnly> dates, CancellationToken cancellationToken) =>
            await SimulateAsync(
                await loader.LoadAsync(riskFreeRateCode, onlyTickers: null, knownOn: null, cancellationToken), riskFreeRateCode, dates, cancellationToken);

        private async Task<IReadOnlyList<AcceptedCompany>> CachedUniverseAsync(string riskFreeRateCode, CancellationToken cancellationToken)
        {
            var dataVersion = await sql.QuerySingleOrDefaultAsync<UniverseDataVersion>(
                UniverseDataVersion.Sql, UniverseDataVersion.Parameters, cancellationToken);
            var cacheKey = (nameof(SimulatePortfolio), riskFreeRateCode);
            if (cache.TryGetValue(cacheKey, out (UniverseDataVersion? Version, IReadOnlyList<AcceptedCompany> Universe) cached) && cached.Version == dataVersion)
            {
                return cached.Universe;
            }

            var universe = await loader.LoadAsync(riskFreeRateCode, onlyTickers: null, knownOn: null, cancellationToken);
            cache.Set(cacheKey, (dataVersion, universe), _universeCachedFor);
            return universe;
        }

        internal static StartDecision StartDecisionOf(IReadOnlyList<AcceptedCompany> universe, DateOnly start, SimulationResult simulation)
        {
            var pricing = new DatePricing(start, universe.ToDictionary(x => x.Ticker, x => x.Prices, StringComparer.Ordinal));
            var snapshot = SnapshotStep.Run(universe, start, StrategyRules.Production, pricing);
            return new StartDecision(
                start,
                [
                    .. snapshot.Companies
                        .GroupBy(x => EntryGate.Evaluate(x.LatestDecision).Reason)
                        .OrderBy(x => x.Key)
                        .Select(x => new ReasonCount(x.Key, x.Count())),
                ],
                simulation.Rankings.FirstOrDefault(x => x.Date == start)?.Ranking ?? [],
                [.. simulation.Trades.Where(x => x.Date == start && x.Side == TradeSide.Buy)]);
        }

        private async Task<Result> SimulateAsync(
            IReadOnlyList<AcceptedCompany> universe, string riskFreeRateCode, IReadOnlyList<DateOnly> dates, CancellationToken cancellationToken)
        {
            var simulation = BacktestPipeline.Run(universe, dates, StrategyRules.Production);
            var benchmarkCurve = Benchmark.Run(universe, dates);

            return new Result(
                simulation,
                benchmarkCurve,
                PerformanceStatistics.From(simulation.Curve),
                PerformanceStatistics.From(benchmarkCurve),
                await LatestRiskFreeRateAsync(riskFreeRateCode, cancellationToken));
        }

        private async Task<LatestRiskFreeRate> LatestRiskFreeRateAsync(string code, CancellationToken cancellationToken)
        {
            var latest = await sql.QuerySingleOrDefaultAsync<LatestRiskFreeRateRow>(
                    LatestRiskFreeRateRow.Sql, new { RiskFreeRateIndicator.Country, Code = code }, cancellationToken)
                ?? throw new InvalidOperationException($"risk-free rate {RiskFreeRateIndicator.Country}/{code} has no values");
            return new LatestRiskFreeRate(latest.Code, latest.Name, latest.Period, latest.Value);
        }
    }
}
