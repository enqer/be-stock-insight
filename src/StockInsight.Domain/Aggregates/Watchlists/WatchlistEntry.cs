using StockInsight.Domain.Aggregates.Common;

namespace StockInsight.Domain.Aggregates.Watchlists;

public sealed class WatchlistEntry : IAggregateRoot
{
    private WatchlistEntry()
    {
    }

    public Guid UserId { get; private init; }
    public Guid InstrumentId { get; private init; }
    public DateTimeOffset AddedAt { get; private init; }
}
