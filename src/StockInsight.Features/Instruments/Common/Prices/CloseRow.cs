namespace StockInsight.Features.Instruments.Common.Prices;

public sealed class CloseRow
{
    public const string Sql = """
        SELECT date, close
        FROM daily_prices
        WHERE instrument_id = @InstrumentId
        ORDER BY date
        """;

    public DateOnly Date { get; init; }
    public double Close { get; init; }
}
