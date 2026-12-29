namespace StockInsight.Domain.Aggregates.Portfolios.Models;

public sealed record PositionValuation(Guid InstrumentId, decimal Quantity, decimal Cost, decimal? Close, decimal? Value)
{
    public decimal? Profit => Value - Cost;
}
