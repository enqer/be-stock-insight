using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Algorithm.Backtest.Models;
using StockInsight.Domain.Algorithm.Backtest.Performance;
using StockInsight.Domain.Algorithm.Backtest.Performance.Models;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Algorithm.Strategy.Ranking.Models;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Backtest.SimulatePortfolio;

public static partial class SimulatePortfolio
{
    public sealed record Response(
        PerformanceStatistics PortfolioStatistics,
        PerformanceStatistics BenchmarkStatistics,
        IReadOnlyList<CurvePoint> PortfolioCurve,
        IReadOnlyList<CurvePoint> BenchmarkCurve,
        IReadOnlyList<Trade> Trades,
        int Buys,
        int Sells,
        int Reentries,
        double Turnover,
        LatestRiskFreeRate RiskFreeRate,
        DateOnly From,
        DateOnly To,
        DateOnly EarliestFrom,
        DateOnly DefaultTo,
        int TargetPositions,
        StartDecision Start);

    public sealed record StartDecision(
        DateOnly Date,
        IReadOnlyList<ReasonCount> Verdicts,
        IReadOnlyList<RankedCandidate> Ranking,
        IReadOnlyList<Trade> Purchases);

    public sealed record ReasonCount(GateReason Reason, int Count);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/backtest", Invoke)
                .WithName(nameof(SimulatePortfolio))
                .WithTags(nameof(Backtest));

        private static async Task<Results<Ok<Response>, ProblemHttpResult>> Invoke(
            DateOnly? from, DateOnly? to, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(from, to, cancellationToken);
    }
}
