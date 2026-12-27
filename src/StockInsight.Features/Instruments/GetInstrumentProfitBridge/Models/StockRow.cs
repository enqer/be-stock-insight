using StockInsight.Domain.Aggregates.Companies.Enums;

namespace StockInsight.Features.Instruments.GetInstrumentProfitBridge.Models;

public sealed class StockRow
{
    public const string Sql = """
        SELECT instrument.company_id, company.financial_profile
        FROM instruments instrument
        INNER JOIN companies company ON instrument.company_id = company.id
        WHERE instrument.ticker = @Ticker
        """;

    public Guid CompanyId { get; init; }
    public FinancialProfile FinancialProfile { get; init; }
}
