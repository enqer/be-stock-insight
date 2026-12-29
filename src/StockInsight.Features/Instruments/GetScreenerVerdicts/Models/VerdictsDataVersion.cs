namespace StockInsight.Features.Instruments.GetScreenerVerdicts.Models;

public sealed class VerdictsDataVersion
{
    public const string Sql = """
        SELECT
            (SELECT count(*) FROM statements) AS statement_count,
            (SELECT count(*) FROM macro_indicator_values) AS macro_value_count,
            (SELECT md5(string_agg(ticker, ',' ORDER BY id)) FROM instruments WHERE kind = @StockKind) AS stock_tickers_hash
        """;

    public long StatementCount { get; init; }
    public long MacroValueCount { get; init; }
    public string? StockTickersHash { get; init; }
}
