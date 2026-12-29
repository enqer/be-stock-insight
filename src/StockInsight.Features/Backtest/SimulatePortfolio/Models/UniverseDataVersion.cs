using StockInsight.Domain.Aggregates.Instruments.Enums;

namespace StockInsight.Features.Backtest.SimulatePortfolio.Models;

public sealed record UniverseDataVersion
{
    public const string Sql = """
        SELECT
            (SELECT count(*) FROM statements) AS statement_count,
            (SELECT count(*)
             FROM daily_prices
             WHERE instrument_id IN (SELECT id FROM instruments WHERE kind <> @CurrencyKind)) AS daily_price_count,
            (SELECT count(*) FROM macro_indicator_values) AS macro_value_count,
            (SELECT md5(string_agg(ticker, ',' ORDER BY id)) FROM instruments WHERE kind = @StockKind) AS stock_tickers_hash
        """;

    public static readonly object Parameters = new { CurrencyKind = InstrumentKind.Currency, StockKind = InstrumentKind.Stock };

    public long StatementCount { get; init; }
    public long DailyPriceCount { get; init; }
    public long MacroValueCount { get; init; }
    public string? StockTickersHash { get; init; }
}
