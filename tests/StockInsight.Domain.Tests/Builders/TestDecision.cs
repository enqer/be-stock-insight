using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality.Enums;
using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Measures;

namespace StockInsight.Domain.Tests.Builders;

internal static class TestDecision
{
    public static DecisionPoint Passing(double? wacc = 0.09) => new()
    {
        PeriodLabel = "Q1 2020",
        PeriodEnd = new DateOnly(2020, 3, 31),
        PublicationDate = new DateOnly(2020, 5, 15),
        PeriodIndex = 0,
        Returns = new ReturnMeasures(Roic: 0.20, Roiic: 0.15, NormalisedRoic: 0.18, CycleYears: 5),
        Capital = new CapitalMeasures(
            InvestedCapital: 500, InvestedCapitalYearAgo: 480, AverageInvestedCapital: 490,
            Debt: new DebtValue(50, DebtSource.Breakdown), Cash: 20),
        CostOfCapital = new CostOfCapitalMeasures(
            BetaRegression: 1.0, BetaUnlevered: 0.8, WindowLeverage: 0.2, WindowLeverageSource: WindowLeverageSource.Window, RiskFreeRate: 0.015,
            Wacc: wacc is { } rate ? new WaccValue(rate, new WaccComponents(0.1, 0.05, 1.0, 0.2, 0.1)) : null),
        Earnings = new EarningsMeasures(TrailingRevenue: 1000, TrailingEbit: 120, TrailingNetIncome: 100),
        Quality = new QualityMeasures(DirectionCriteriaMet: 3, CashConversion: 1.0, Shares: 1000, ShareBase: ShareBase.Unified, Dilution: 0.0),
    };
}
