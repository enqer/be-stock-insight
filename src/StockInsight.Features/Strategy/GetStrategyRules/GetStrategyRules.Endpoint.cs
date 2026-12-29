using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Strategy.GetStrategyRules;

public static partial class GetStrategyRules
{
    public sealed record Response(
        int TargetPositions,
        double RebalanceLowerBand,
        double RebalanceUpperBand,
        int MaxEntryPriceAgeDays,
        int MinCandidates,
        double BacktestCostBasisPoints);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/strategy", Invoke)
                .WithName(nameof(GetStrategyRules))
                .WithTags(nameof(Strategy));

        private static Ok<Response> Invoke(Handler handler) => TypedResults.Ok(handler.Handle());
    }
}
