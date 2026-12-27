using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Watchlist.GetWatchlist.Models;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Watchlist.GetWatchlist;

public static partial class GetWatchlist
{
    internal sealed class Handler(ISqlRepository sql, ICurrentUser currentUser) : IHandler
    {
        public async Task<IReadOnlyList<string>> HandleAsync(CancellationToken cancellationToken) =>
        [
            .. (await sql.QueryAsync<WatchedStockRow>(WatchedStockRow.Sql, new { UserId = currentUser.Id }, cancellationToken))
                .Select(x => x.Ticker),
        ];
    }
}
