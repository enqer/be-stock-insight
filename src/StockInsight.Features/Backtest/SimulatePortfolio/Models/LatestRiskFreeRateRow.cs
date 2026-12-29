namespace StockInsight.Features.Backtest.SimulatePortfolio.Models;

public sealed class LatestRiskFreeRateRow
{
    public const string Sql = """
        SELECT indicator.code, indicator.name, latest.period, latest.value
        FROM macro_indicators indicator
        CROSS JOIN LATERAL (
            SELECT macro_value.period, macro_value.value
            FROM macro_indicator_values macro_value
            WHERE macro_value.indicator_id = indicator.id
            ORDER BY macro_value.period DESC, macro_value.fetched_at DESC
            LIMIT 1
        ) latest
        WHERE indicator.country = @Country AND indicator.code = @Code
        """;

    public string Code { get; init; } = string.Empty;
    public string? Name { get; init; }
    public DateOnly Period { get; init; }
    public double Value { get; init; }
}
