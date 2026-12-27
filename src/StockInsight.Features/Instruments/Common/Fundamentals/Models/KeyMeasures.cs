using StockInsight.Domain.Aggregates.Companies;

namespace StockInsight.Features.Instruments.Common.Fundamentals.Models;

public sealed record KeyMeasures(
    Statement? LatestReport,
    double? MarketCap,
    double? PriceToEarnings,
    double? PriceToBook,
    double? PriceToSales,
    double? EnterpriseValueToEbitda,
    double? DividendYield,
    double? ReturnOnEquity,
    double? NetMargin,
    double? RevenueGrowth,
    double? NetProfitGrowth)
{
    public static KeyMeasures None { get; } = new(null, null, null, null, null, null, null, null, null, null, null);
}
