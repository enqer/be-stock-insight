using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Watchlist.AddToWatchlist;

public static partial class AddToWatchlist
{
    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPut("/watchlist/{ticker}", Invoke)
                .WithName(nameof(AddToWatchlist))
                .WithTags(nameof(Watchlist));

        private static async Task<Results<NoContent, NotFound>> Invoke(string ticker, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, cancellationToken);
    }
}
