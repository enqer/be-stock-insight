namespace StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Models;

public sealed class DecisionRunRow
{
    public const string Sql = """
        SELECT id, decision_date, executed_on
        FROM decision_runs
        WHERE portfolio_id = @PortfolioId
        ORDER BY decision_date DESC
        """;

    public Guid Id { get; init; }
    public DateOnly DecisionDate { get; init; }
    public DateOnly ExecutedOn { get; init; }
}
