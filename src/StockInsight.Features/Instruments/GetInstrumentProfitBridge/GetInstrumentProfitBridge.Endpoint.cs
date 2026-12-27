using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;

namespace StockInsight.Features.Instruments.GetInstrumentProfitBridge;

public static partial class GetInstrumentProfitBridge
{
    public sealed record Response(ProfitBridge? Bridge);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/instruments/{ticker}/profit-bridge", Invoke)
                .WithName(nameof(GetInstrumentProfitBridge))
                .WithTags(nameof(Instruments));

        private static async Task<Results<Ok<Response>, NotFound>> Invoke(string ticker, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, cancellationToken) is { } bridge ? TypedResults.Ok(bridge) : TypedResults.NotFound();
    }
}
