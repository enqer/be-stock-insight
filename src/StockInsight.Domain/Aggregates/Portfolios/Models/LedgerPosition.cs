namespace StockInsight.Domain.Aggregates.Portfolios.Models;

internal sealed record LedgerPosition(Guid PortfolioId, int Sequence, Guid? RequestId);
