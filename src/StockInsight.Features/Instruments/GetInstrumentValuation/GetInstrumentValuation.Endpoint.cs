using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;

namespace StockInsight.Features.Instruments.GetInstrumentValuation;

public static partial class GetInstrumentValuation
{
    public sealed record Response(ValuationMultiple Multiple, IReadOnlyList<ValuationMultiple> AvailableMultiples, IReadOnlyList<ValuationPoint> Points);

    public sealed record ValuationPoint(DateOnly Date, double? Value);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/instruments/{ticker}/valuation", Invoke)
                .WithName(nameof(GetInstrumentValuation))
                .WithTags(nameof(Instruments));

        private static async Task<Results<Ok<Response>, NotFound>> Invoke(string ticker, ValuationMultiple? multiple, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, multiple, cancellationToken) is { } valuation ? TypedResults.Ok(valuation) : TypedResults.NotFound();
    }
}
