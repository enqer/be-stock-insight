using StockInsight.Domain.Aggregates.Companies.Enums;

namespace StockInsight.Features.Instruments.GetInstrumentAssessment.Models;

public sealed class StockRow
{
    public const string Sql = """
        SELECT company.financial_profile
        FROM instruments instrument
        INNER JOIN companies company ON instrument.company_id = company.id
        WHERE instrument.ticker = @Ticker
        """;

    public FinancialProfile FinancialProfile { get; init; }
}
