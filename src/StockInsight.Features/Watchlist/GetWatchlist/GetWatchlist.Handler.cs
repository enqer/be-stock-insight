using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Watchlist.GetWatchlist;

public static partial class GetWatchlist
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<IReadOnlyList<string>> HandleAsync(CancellationToken cancellationToken)
        {
            var tickers = await dbContext.WatchlistEntries
                .Where(x => x.UserId == currentUser.Id)
                .OrderBy(x => x.AddedAt)
                .Join(dbContext.Instruments, x => x.InstrumentId, y => y.Id, (x, y) => y.Ticker)
                .ToListAsync(cancellationToken);
            return [.. tickers.Select(x => x.Symbol)];
        }
    }
}
