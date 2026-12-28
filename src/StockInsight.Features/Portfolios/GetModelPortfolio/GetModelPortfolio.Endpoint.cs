using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.GetModelPortfolio;

public static partial class GetModelPortfolio
{
    public sealed record Response(
        DateOnly NextDecisionDate,
        bool NextDecisionPending,
        int TargetPositions,
        double RebalanceLowerBand,
        double RebalanceUpperBand,
        double BacktestCostBasisPoints,
        decimal StartingCapital,
        DateOnly? StartDecisionDate,
        Summary? Summary,
        IReadOnlyList<Position> Positions,
        IReadOnlyList<CurvePoint> Curve);

    public sealed record Summary(
        DateOnly StartedOn,
        decimal StartingCapital,
        decimal Cash,
        decimal? Value,
        double? Return,
        double? BenchmarkReturn,
        DateOnly? LastDecisionDate,
        DateOnly? LastExecutedOn);

    public sealed record Position(
        string Ticker,
        string Name,
        decimal Quantity,
        DateOnly HeldSince,
        decimal Cost,
        DateOnly? PriceDate,
        decimal? Close,
        decimal? Value,
        decimal? Profit,
        double? Weight);

    public sealed record CurvePoint(DateOnly Date, double Portfolio, double Benchmark);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/model-portfolio", Invoke)
                .WithName(nameof(GetModelPortfolio))
                .WithTags(nameof(Portfolios));

        private static async Task<Response> Invoke(Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(cancellationToken);
    }
}
