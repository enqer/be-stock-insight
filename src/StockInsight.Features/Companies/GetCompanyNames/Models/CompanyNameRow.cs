namespace StockInsight.Features.Companies.GetCompanyNames.Models;

public sealed class CompanyNameRow
{
    public const string Sql = """
        SELECT ticker, name
        FROM instruments
        WHERE kind = @InstrumentKind
        ORDER BY ticker
        """;

    public string Ticker { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}
