using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Instruments.GetInstrumentValuation.Enums;

namespace StockInsight.Features.Instruments.GetInstrumentValuation;

public static partial class GetInstrumentValuation
{
    public sealed record Response(ValuationMultiple? Multiple, IReadOnlyList<ValuationMultiple> AvailableMultiples, IReadOnlyList<ValuationPoint> Points);

    public sealed record ValuationPoint(DateOnly Date, double? Value);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/instruments/{ticker}/valuation", Invoke)
                .WithName(nameof(GetInstrumentValuation))
                .WithTags(nameof(Instruments));

        private static async Task<Ok<Response>> Invoke(string ticker, ValuationMultiple? multiple, Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(ticker, multiple, cancellationToken));
    }
}
