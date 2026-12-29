using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Gate;

namespace StockInsight.Features.Instruments.GetInstrumentAssessment;

public static partial class GetInstrumentAssessment
{
    internal static Decision DecisionOf(DecisionPoint point) =>
        new(
            point.PeriodLabel,
            point.PublicationDate,
            EntryGate.Evaluate(point).Reason,
            [.. EntryGate.CheckAll(point).Select(x => new Condition(x.FailureReason, x.Status))],
            point.Returns.Roic,
            point.CostOfCapital.Wacc?.Rate,
            QualityComponents.From(point)?.Headroom,
            point.Returns.Roiic,
            point.Returns.NormalisedRoic,
            point.Quality.DirectionCriteriaMet,
            point.Quality.Dilution,
            point.Quality.CashConversion,
            point.CostOfCapital.Wacc?.Components.LeveredBeta,
            IsFallbackBeta: point.CostOfCapital.BetaRegression is null,
            point.CostOfCapital.RiskFreeRate);
}
