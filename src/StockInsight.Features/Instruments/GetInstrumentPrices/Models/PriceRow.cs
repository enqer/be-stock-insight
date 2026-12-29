namespace StockInsight.Features.Instruments.GetInstrumentPrices.Models;

public sealed class PriceRow
{
    public const string Sql = """
        SELECT date, close, volume
        FROM daily_prices
        WHERE instrument_id = @InstrumentId
        ORDER BY date
        """;

    public DateOnly Date { get; init; }
    public double Close { get; init; }
    public double? Volume { get; init; }
}
