using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Decisions.Measures;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;

namespace StockInsight.Domain.Algorithm.Decisions.Pipeline.Steps;

public static class DecisionMeasuresStep
{
    public static IReadOnlyList<DecisionPoint> Run(
        PreparedQuarters prepared, IReadOnlyList<PeriodMeasures> periodsByPublication, PriceSeries prices, PriceSeries indexPrices, RiskFreeRate riskFreeRate)
    {
        var quarters = prepared.Quarters;
        var series = new List<DecisionPoint>(periodsByPublication.Count);
        for (var position = 0; position < periodsByPublication.Count; position++)
        {
            var period = periodsByPublication[position];
            var fourDecisionsEarlierOrFirst = periodsByPublication[Math.Max(0, position - 4)];
            var decisionDate = period.PublicationDate;
            var capital = CapitalMeasures.At(quarters, period.PeriodIndex, prepared.MinoritiesInsideEquity);

            series.Add(new DecisionPoint
            {
                PeriodLabel = period.PeriodLabel,
                PeriodEnd = period.PeriodEnd,
                PublicationDate = period.PublicationDate,
                PeriodIndex = period.PeriodIndex,
                Returns = ReturnMeasures.At(quarters, period, capital),
                Capital = capital,
                CostOfCapital = CostOfCapitalMeasures.At(quarters, period.PeriodIndex, decisionDate, prices, indexPrices, riskFreeRate),
                Earnings = EarningsMeasures.At(quarters, period),
                Quality = QualityMeasures.At(quarters, prepared.MinoritiesInsideEquity, period, fourDecisionsEarlierOrFirst),
            });
        }

        return series;
    }
}
