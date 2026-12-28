namespace StockInsight.Features.Portfolios.Common.Sessions;

public sealed class LatestClosedStockSessionRow
{
    public const string Sql = """
        SELECT max(latest.date) AS date
        FROM instruments instrument
        CROSS JOIN LATERAL (
            SELECT prices.date
            FROM daily_prices prices
            WHERE prices.instrument_id = instrument.id AND prices.date < @Today
            ORDER BY prices.date DESC
            LIMIT 1
        ) latest
        WHERE instrument.kind = @InstrumentKind
        """;

    public DateOnly? Date { get; init; }
}
