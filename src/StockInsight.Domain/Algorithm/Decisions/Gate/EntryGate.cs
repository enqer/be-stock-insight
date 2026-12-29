using System.Globalization;
using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions;
using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Models;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate.Models;

namespace StockInsight.Domain.Algorithm.Decisions.Gate;

public static class EntryGate
{
    private static readonly IReadOnlyList<IEntryCondition> _conditions =
    [
        new WaccAvailableCondition(),
        new DirectionCondition(),
        new RoicAboveWaccCondition(),
        new RoiicNotBelowWaccCondition(),
        new DilutionCondition(),
        new EarningsAnomalyCondition(),
    ];

    public static IReadOnlyList<ConditionCheck> CheckAll(DecisionPoint point) => [.. _conditions.Select(x => x.Check(point))];

    public static GateVerdict Evaluate(DecisionPoint point)
    {
        foreach (var condition in _conditions)
        {
            var check = condition.Check(point);
            if (check.Status == ConditionStatus.Failed)
            {
                return new GateVerdict(Passed: false, check.FailureReason, check.ExplainFailure!);
            }
        }

        return new GateVerdict(Passed: true, GateReason.Passed, () => PassedExplanation(point));
    }

    private static string PassedExplanation(DecisionPoint point)
    {
        var roic = point.Returns.Roic!.Value;
        var wacc = point.CostOfCapital.Wacc!.Rate;
        var headroom = QualityComponents.From(point)!.Headroom;
        return string.Create(CultureInfo.InvariantCulture, $"ROIC {roic * 100:F0}% vs WACC {wacc * 100:F1}% (zapas {headroom * 100:F0}%)");
    }
}
