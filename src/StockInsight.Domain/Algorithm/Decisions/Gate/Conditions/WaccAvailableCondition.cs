using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Models;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;

namespace StockInsight.Domain.Algorithm.Decisions.Gate.Conditions;

public sealed class WaccAvailableCondition : IEntryCondition
{
    public ConditionCheck Check(DecisionPoint point) =>
        point.CostOfCapital.Wacc?.Rate is not null
            ? ConditionCheck.Passed(GateReason.NoWacc)
            : ConditionCheck.Failed(GateReason.NoWacc, () => "brak WACC");
}
