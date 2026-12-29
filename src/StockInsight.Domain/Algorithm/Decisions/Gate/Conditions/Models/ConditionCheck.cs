using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;

namespace StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Models;

public sealed record ConditionCheck(GateReason FailureReason, ConditionStatus Status, Func<string>? ExplainFailure)
{
    public static ConditionCheck Passed(GateReason failureReason) => new(failureReason, ConditionStatus.Passed, ExplainFailure: null);

    public static ConditionCheck Failed(GateReason failureReason, Func<string> explainFailure) => new(failureReason, ConditionStatus.Failed, explainFailure);

    public static ConditionCheck Skipped(GateReason failureReason) => new(failureReason, ConditionStatus.Skipped, ExplainFailure: null);
}
