using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Watchlist.RemoveFromWatchlist;

public static partial class RemoveFromWatchlist
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<NoContent> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            var symbol = new Ticker(ticker);
            await dbContext.WatchlistEntries
                .Where(x => x.UserId == currentUser.Id && dbContext.Instruments.Any(y => y.Id == x.InstrumentId && y.Ticker == symbol))
                .ExecuteDeleteAsync(cancellationToken);
            return TypedResults.NoContent();
        }
    }
}
