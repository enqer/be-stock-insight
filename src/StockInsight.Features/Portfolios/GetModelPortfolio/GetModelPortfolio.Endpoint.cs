using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.GetModelPortfolio;

public static partial class GetModelPortfolio
{
    public sealed record Response(
        DateOnly NextDecisionDate,
        bool NextDecisionPending,
        decimal StartingCapital,
        DateOnly? StartDecisionDate,
        Summary? Summary,
        IReadOnlyList<Position> Positions,
        IReadOnlyList<CurvePoint> Curve);

    public sealed record Summary(
        DateOnly StartedOn,
        decimal NetDeposits,
        decimal Cash,
        decimal? Value,
        double? Return,
        double? BenchmarkReturn,
        DateOnly? LastDecisionDate);

    public sealed record Position(
        string Ticker,
        string Name,
        DateOnly HeldSince,
        decimal Cost,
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

        private static async Task<Ok<Response>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
