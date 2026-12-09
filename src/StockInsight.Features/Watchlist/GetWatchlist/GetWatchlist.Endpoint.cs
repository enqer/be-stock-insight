using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Watchlist.GetWatchlist;

public static partial class GetWatchlist
{
    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/watchlist", Invoke)
                .WithName(nameof(GetWatchlist))
                .WithTags(nameof(Watchlist));

        private static async Task<Ok<IReadOnlyList<string>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
