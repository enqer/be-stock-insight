using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Watchlist.RemoveFromWatchlist;

public static partial class RemoveFromWatchlist
{
    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapDelete("/watchlist/{ticker}", Invoke)
                .WithName(nameof(RemoveFromWatchlist))
                .WithTags(nameof(Watchlist));

        private static async Task<NoContent> Invoke(string ticker, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, cancellationToken);
    }
}
