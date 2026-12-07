namespace StockInsight.Features.Currencies.GetCurrencies.Models;

public sealed class CurrencyRow
{
    public const string Sql = """
        SELECT
            instrument.id,
            instrument.ticker,
            instrument.name,
            latest_rate.date,
            latest_rate.rate,
            latest_rate.previous_rate,
            recent.recent_rates
        FROM instruments instrument
        LEFT JOIN LATERAL (
            SELECT
                rates.date,
                rates.close AS rate,
                LEAD(rates.close) OVER (ORDER BY rates.date DESC) AS previous_rate
            FROM daily_prices rates
            WHERE rates.instrument_id = instrument.id
            ORDER BY rates.date DESC
            LIMIT 1
        ) latest_rate ON true
        LEFT JOIN LATERAL (
            SELECT array_agg(rates.close ORDER BY rates.date) AS recent_rates
            FROM daily_prices rates
            WHERE rates.instrument_id = instrument.id
                AND rates.date > @YearAgo
        ) recent ON true
        WHERE instrument.kind = @InstrumentKind
        ORDER BY instrument.ticker
        """;

    public Guid Id { get; init; }
    public string Ticker { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public DateOnly? Date { get; init; }
    public double? Rate { get; init; }
    public double? PreviousRate { get; init; }
    public IReadOnlyList<double>? RecentRates { get; init; }
}
