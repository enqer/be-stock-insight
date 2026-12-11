using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Instruments.GetScreener;

public static partial class GetScreener
{
    public sealed record Response(
        string Ticker,
        string Name,
        string? MacroSector,
        string? Sector,
        double? Close,
        double? MarketCap,
        double? PriceToEarnings,
        double? PriceToBook,
        double? PriceToSales,
        double? EnterpriseValueToEbitda,
        double? DividendYield,
        double? ReturnOnEquity,
        double? NetMargin,
        double? RevenueGrowth,
        double? NetProfitGrowth);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/screener", Invoke)
                .WithName(nameof(GetScreener))
                .WithTags(nameof(Instruments));

        private static async Task<Ok<IReadOnlyList<Response>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
