using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market.Models;

namespace StockInsight.Domain.Tests.Builders;

internal static class TestRiskFreeRate
{
    public static RiskFreeRate Constant() => new([new RiskFreeRateEntry(new DateOnly(2000, 1, 1), 0.05)]);
}
