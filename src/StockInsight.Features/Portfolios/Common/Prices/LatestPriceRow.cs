namespace StockInsight.Features.Portfolios.Common.Prices;

public sealed class LatestPriceRow
{
    public const string Sql = """
        SELECT instrument.id AS instrument_id, latest.date, latest.close
        FROM unnest(@InstrumentIds) AS instrument(id)
        CROSS JOIN LATERAL (
            SELECT prices.date, prices.close
            FROM daily_prices prices
            WHERE prices.instrument_id = instrument.id
            ORDER BY prices.date DESC
            LIMIT 1
        ) latest
        """;

    public Guid InstrumentId { get; init; }
    public DateOnly Date { get; init; }
    public double Close { get; init; }
}
