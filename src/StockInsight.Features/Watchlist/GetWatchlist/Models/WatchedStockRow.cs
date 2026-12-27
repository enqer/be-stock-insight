namespace StockInsight.Features.Watchlist.GetWatchlist.Models;

public sealed class WatchedStockRow
{
    public const string Sql = """
        SELECT instrument.ticker
        FROM watchlist_entries entry
        INNER JOIN instruments instrument ON entry.instrument_id = instrument.id
        WHERE entry.user_id = @UserId
        ORDER BY entry.added_at
        """;

    public string Ticker { get; init; } = string.Empty;
}
