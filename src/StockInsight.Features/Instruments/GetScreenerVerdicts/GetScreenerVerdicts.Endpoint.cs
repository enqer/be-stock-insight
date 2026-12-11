using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Instruments.GetScreenerVerdicts;

public static partial class GetScreenerVerdicts
{
    public sealed record Response(string Ticker, GateReason GateReason);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/screener/verdicts", Invoke)
                .WithName(nameof(GetScreenerVerdicts))
                .WithTags(nameof(Instruments));

        private static async Task<Ok<IReadOnlyList<Response>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
