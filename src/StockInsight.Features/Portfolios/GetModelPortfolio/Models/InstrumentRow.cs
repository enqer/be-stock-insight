namespace StockInsight.Features.Portfolios.GetModelPortfolio.Models;

public sealed class InstrumentRow
{
    public const string Sql = """
        SELECT id, ticker, name
        FROM instruments
        WHERE id = ANY(@InstrumentIds) OR ticker = @BenchmarkTicker
        """;

    public Guid Id { get; init; }
    public string Ticker { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}
