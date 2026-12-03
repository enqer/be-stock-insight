namespace StockInsight.Domain.Aggregates.Portfolios.Models;

public sealed record PortfolioHoldings(decimal Cash, IReadOnlyDictionary<Guid, decimal> Positions);
