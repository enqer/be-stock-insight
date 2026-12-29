using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Returns;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using NormalisedRoicMetric = StockInsight.Domain.Algorithm.Calculations.Metrics.Returns.NormalisedRoic;

namespace StockInsight.Domain.Algorithm.Decisions.Measures;

public sealed record ReturnMeasures(
    double? Roic,
    double? Roiic,
    double? NormalisedRoic,
    int CycleYears)
{
    public static ReturnMeasures At(IReadOnlyList<Quarter> quarters, PeriodMeasures period, CapitalMeasures capital)
    {
        var cycleYears = CycleLength.Years(quarters, period.PeriodIndex);
        return new ReturnMeasures(
            period.Roic,
            period.Roiic,
            NormalisedRoicMetric.At(quarters, period.PeriodIndex, cycleYears, capital.InvestedCapital, capital.AverageInvestedCapital).OkValue,
            cycleYears);
    }
}
