using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Instruments.GetInstrumentTrend.Models;

namespace StockInsight.Features.Instruments.GetInstrumentTrend;

public static partial class GetInstrumentTrend
{
    public sealed record Response(PriceTrendMeasures? Trend, double? MarketReturnLastMonth);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/instruments/{ticker}/trend", Invoke)
                .WithName(nameof(GetInstrumentTrend))
                .WithTags(nameof(Instruments));

        private static async Task<Results<Ok<Response>, NotFound>> Invoke(string ticker, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, cancellationToken) is { } trend ? TypedResults.Ok(trend) : TypedResults.NotFound();
    }
}
