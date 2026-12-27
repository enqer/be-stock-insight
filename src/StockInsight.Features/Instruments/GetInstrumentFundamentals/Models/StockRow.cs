using StockInsight.Domain.Aggregates.Companies.Enums;

namespace StockInsight.Features.Instruments.GetInstrumentFundamentals.Models;

public sealed class StockRow
{
    public const string Sql = """
        SELECT
            instrument.company_id,
            company.financial_profile,
            latest_price.date AS price_date,
            latest_price.close
        FROM instruments instrument
        INNER JOIN companies company ON instrument.company_id = company.id
        LEFT JOIN LATERAL (
            SELECT prices.date, prices.close
            FROM daily_prices prices
            WHERE prices.instrument_id = instrument.id
            ORDER BY prices.date DESC
            LIMIT 1
        ) latest_price ON true
        WHERE instrument.ticker = @Ticker
        """;

    public Guid CompanyId { get; init; }
    public FinancialProfile FinancialProfile { get; init; }
    public DateOnly? PriceDate { get; init; }
    public double? Close { get; init; }
}
