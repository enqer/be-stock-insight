using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Algorithm.Backtest.Models;
using StockInsight.Domain.Algorithm.Backtest.Performance;
using StockInsight.Domain.Algorithm.Backtest.Performance.Models;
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
        LatestRiskFreeRate RiskFreeRate);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/backtest", Invoke)
                .WithName(nameof(SimulatePortfolio))
                .WithTags(nameof(Backtest));

        private static async Task<Ok<Response>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
