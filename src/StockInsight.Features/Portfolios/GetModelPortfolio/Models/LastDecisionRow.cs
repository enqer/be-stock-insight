namespace StockInsight.Features.Portfolios.GetModelPortfolio.Models;

public sealed class LastDecisionRow
{
    public const string Sql = """
        SELECT
            decision_date,
            executed_on,
            (SELECT min(first.decision_date) FROM decision_runs first WHERE first.portfolio_id = @PortfolioId) AS first_decision_date
        FROM decision_runs
        WHERE portfolio_id = @PortfolioId
        ORDER BY decision_date DESC
        LIMIT 1
        """;

    public DateOnly FirstDecisionDate { get; init; }
    public DateOnly DecisionDate { get; init; }
    public DateOnly ExecutedOn { get; init; }
}
