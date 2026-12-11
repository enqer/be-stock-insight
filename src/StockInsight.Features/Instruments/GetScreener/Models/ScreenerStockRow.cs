namespace StockInsight.Features.Instruments.GetScreener.Models;

public sealed class ScreenerStockRow
{
    public const string Sql = """
        SELECT
            instrument.company_id,
            instrument.ticker,
            instrument.name,
            sector.macro_sector,
            sector.name AS sector,
            latest_price.date AS price_date,
            latest_price.close
        FROM instruments instrument
        INNER JOIN companies company ON instrument.company_id = company.id
        LEFT JOIN sectors sector ON company.sector_id = sector.id
        LEFT JOIN LATERAL (
            SELECT prices.date, prices.close
            FROM daily_prices prices
            WHERE prices.instrument_id = instrument.id
            ORDER BY prices.date DESC
            LIMIT 1
        ) latest_price ON true
        WHERE instrument.kind = @InstrumentKind
        ORDER BY instrument.ticker
        """;

    public Guid CompanyId { get; init; }
    public string Ticker { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? MacroSector { get; init; }
    public string? Sector { get; init; }
    public DateOnly? PriceDate { get; init; }
    public double? Close { get; init; }
}
