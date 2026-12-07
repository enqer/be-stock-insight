using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Currencies.GetCurrencies;

public static partial class GetCurrencies
{
    public sealed record Response(
        Guid Id,
        string Ticker,
        string Code,
        string Name,
        DateOnly? Date,
        double? Rate,
        double? PreviousRate,
        IReadOnlyList<double> RecentRates);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/currencies", Invoke)
                .WithName(nameof(GetCurrencies))
                .WithTags(nameof(Currencies));

        private static async Task<Ok<IReadOnlyList<Response>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
