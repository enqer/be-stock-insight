namespace StockInsight.Domain.Aggregates.Portfolios.Models;

public sealed record PortfolioValuation(decimal Cash, decimal NetDeposits, IReadOnlyList<PositionValuation> Positions)
{
    public decimal? Value => Positions.All(x => x.Value is not null) ? Cash + Positions.Sum(x => x.Value!.Value) : null;

    public decimal? Profit => Value - NetDeposits;
}
