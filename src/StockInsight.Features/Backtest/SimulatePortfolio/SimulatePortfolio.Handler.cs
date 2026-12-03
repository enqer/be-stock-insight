using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Algorithm.Backtest.Models;
using StockInsight.Domain.Algorithm.Backtest.Performance;
using StockInsight.Domain.Algorithm.Backtest.Performance.Models;
using StockInsight.Domain.Algorithm.Strategy.Models;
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

    internal sealed class Handler(DecisionUniverseLoader loader, AppDbContext dbContext, TimeProvider time) : IHandler
    {
        public async Task<Response> HandleAsync(CancellationToken cancellationToken)
        {
            var decisionDatesUpToToday = BacktestCalendar.UpTo(MarketTime.Today(time));
            var result = await SimulateAsync(RiskFreeRateIndicator.NbpReferenceRateCode, decisionDatesUpToToday, cancellationToken);
            return new Response(
                result.PortfolioStatistics,
                result.BenchmarkStatistics,
                result.Portfolio.Curve,
                result.BenchmarkCurve,
                result.Portfolio.Trades,
                result.Portfolio.Buys,
                result.Portfolio.Sells,
                result.Portfolio.Reentries,
                result.Portfolio.Turnover,
                result.RiskFreeRate);
        }

        public async Task<Result> SimulateAsync(string riskFreeRateCode, IReadOnlyList<DateOnly> dates, CancellationToken cancellationToken)
        {
            var universe = await loader.LoadAsync(riskFreeRateCode, onlyTickers: null, knownOn: null, cancellationToken);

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
            var indicator = await dbContext.MacroIndicators.AsNoTracking()
                .SingleAsync(x => x.Country == RiskFreeRateIndicator.Country && x.Code == code, cancellationToken);
            var latestValue = await dbContext.MacroIndicatorValues.AsNoTracking()
                .Where(x => x.IndicatorId == indicator.Id)
                .OrderByDescending(x => x.Period)
                .ThenByDescending(x => x.FetchedAt)
                .FirstAsync(cancellationToken);
            return new LatestRiskFreeRate(indicator.Code, indicator.Name, latestValue.Period, latestValue.Value);
        }
    }
}
