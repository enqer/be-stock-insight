using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Instruments.GetInstrumentFundamentals;

public static partial class GetInstrumentFundamentals
{
    public sealed record Response(
        DateOnly? PriceDate,
        double? MarketCap,
        double? PriceToEarnings,
        double? PriceToBook,
        double? DividendYield,
        double? ReturnOnEquity,
        DateOnly? LatestReportPeriod);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/instruments/{ticker}/fundamentals", Invoke)
                .WithName(nameof(GetInstrumentFundamentals))
                .WithTags(nameof(Instruments));

        private static async Task<Results<Ok<Response>, NotFound>> Invoke(string ticker, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, cancellationToken) is { } fundamentals ? TypedResults.Ok(fundamentals) : TypedResults.NotFound();
    }
}
