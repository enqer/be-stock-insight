namespace StockInsight.Features.Instruments.GetInstrumentTrend.Models;

public sealed class MarketReturnRow
{
    public const string Sql = """
        SELECT percentile_cont(0.5) WITHIN GROUP (ORDER BY latest.close / month_ago.close - 1) AS median_return
        FROM instruments instrument
        JOIN LATERAL (
            SELECT prices.date, prices.close
            FROM daily_prices prices
            WHERE prices.instrument_id = instrument.id AND prices.date <= @AsOf
            ORDER BY prices.date DESC
            LIMIT 1
        ) latest ON true
        JOIN LATERAL (
            SELECT prices.close
            FROM daily_prices prices
            WHERE prices.instrument_id = instrument.id AND prices.date <= @MonthAgo AND prices.date >= @OldestMonthAgoReference
            ORDER BY prices.date DESC
            LIMIT 1
        ) month_ago ON true
        WHERE instrument.kind = @InstrumentKind AND latest.date >= @OldestLatestClose
        """;

    public double? MedianReturn { get; init; }
}
