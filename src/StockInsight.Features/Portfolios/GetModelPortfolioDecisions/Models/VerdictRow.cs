namespace StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Models;

public sealed class VerdictRow
{
    public const string Sql = """
        SELECT verdict.decision_run_id, verdict.instrument_id, verdict.reason
        FROM decision_verdicts verdict
        INNER JOIN decision_runs run ON verdict.decision_run_id = run.id
        WHERE run.portfolio_id = @PortfolioId
        """;

    public Guid DecisionRunId { get; init; }
    public Guid InstrumentId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
