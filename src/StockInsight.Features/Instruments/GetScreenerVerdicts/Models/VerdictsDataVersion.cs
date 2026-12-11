namespace StockInsight.Features.Instruments.GetScreenerVerdicts.Models;

public sealed class VerdictsDataVersion
{
    public const string Sql = """
        SELECT
            (SELECT count(*) FROM statements) AS statement_count,
            (SELECT count(*) FROM macro_indicator_values) AS macro_value_count
        """;

    public long StatementCount { get; init; }
    public long MacroValueCount { get; init; }
}
