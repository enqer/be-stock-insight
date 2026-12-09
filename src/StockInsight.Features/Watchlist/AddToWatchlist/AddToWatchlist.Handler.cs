using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Watchlist.AddToWatchlist;

public static partial class AddToWatchlist
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider time) : IHandler
    {
        public async Task<Results<NoContent, NotFound>> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            var symbol = new Ticker(ticker);
            var stockId = await dbContext.Instruments
                .Where(x => x.Kind == InstrumentKind.Stock && x.Ticker == symbol)
                .Select(x => (Guid?)x.Id)
                .SingleOrDefaultAsync(cancellationToken);
            if (stockId is null)
            {
                return TypedResults.NotFound();
            }

            await dbContext.Database.ExecuteSqlAsync(
                $"INSERT INTO watchlist_entries (user_id, instrument_id, added_at) VALUES ({currentUser.Id}, {stockId}, {time.GetUtcNow()}) ON CONFLICT DO NOTHING",
                cancellationToken);
            return TypedResults.NoContent();
        }
    }
}
