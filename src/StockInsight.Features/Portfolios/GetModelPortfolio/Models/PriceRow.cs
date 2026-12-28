namespace StockInsight.Features.Portfolios.GetModelPortfolio.Models;

public sealed class PriceRow
{
    public const string Sql = """
        SELECT instrument_id, date, close
        FROM daily_prices
        WHERE instrument_id = ANY(@InstrumentIds) AND date >= @From
        ORDER BY date
        """;

    public Guid InstrumentId { get; init; }
    public DateOnly Date { get; init; }
    public double Close { get; init; }
}
