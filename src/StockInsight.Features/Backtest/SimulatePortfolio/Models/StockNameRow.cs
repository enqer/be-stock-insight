namespace StockInsight.Features.Backtest.SimulatePortfolio.Models;

public sealed class StockNameRow
{
    public const string Sql = """
        SELECT ticker, name
        FROM instruments
        WHERE kind = @InstrumentKind
        """;

    public string Ticker { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}
