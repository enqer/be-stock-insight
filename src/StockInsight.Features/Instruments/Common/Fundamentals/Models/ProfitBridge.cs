using StockInsight.Features.Instruments.Common.Fundamentals.Enums;

namespace StockInsight.Features.Instruments.Common.Fundamentals.Models;

public sealed record ProfitBridge(
    DateOnly Period,
    MarginBasis MarginBasis,
    double PreviousNetProfit,
    double NetProfit,
    double PreviousRevenue,
    double Revenue,
    double PreviousMargin,
    double Margin,
    IReadOnlyList<BridgeFactor> Factors);
