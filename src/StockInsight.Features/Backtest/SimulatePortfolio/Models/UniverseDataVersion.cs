namespace StockInsight.Features.Backtest.SimulatePortfolio.Models;

public sealed class UniverseDataVersion
{
    public const string Sql = """
        SELECT
            (SELECT count(*) FROM statements) AS statement_count,
            (SELECT count(*) FROM daily_prices) AS daily_price_count,
            (SELECT count(*) FROM macro_indicator_values) AS macro_value_count
        """;

    public long StatementCount { get; init; }
    public long DailyPriceCount { get; init; }
    public long MacroValueCount { get; init; }
}
