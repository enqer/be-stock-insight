namespace StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Models;

public sealed class RankingRow
{
    public const string Sql = """
        SELECT
            entry.decision_run_id,
            entry.position,
            entry.instrument_id,
            instrument.ticker,
            instrument.name,
            entry.score,
            entry.headroom_percentile,
            entry.roiic_percentile,
            entry.cash_conversion_percentile
        FROM decision_ranking_entries entry
        INNER JOIN decision_runs run ON entry.decision_run_id = run.id
        INNER JOIN instruments instrument ON entry.instrument_id = instrument.id
        WHERE run.portfolio_id = @PortfolioId
        ORDER BY entry.decision_run_id, entry.position
        """;

    public Guid DecisionRunId { get; init; }
    public int Position { get; init; }
    public Guid InstrumentId { get; init; }
    public string Ticker { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public double Score { get; init; }
    public double HeadroomPercentile { get; init; }
    public double RoiicPercentile { get; init; }
    public double CashConversionPercentile { get; init; }
}
