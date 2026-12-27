using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Algorithm.Decisions.Gate.Conditions.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Enums;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Instruments.GetInstrumentAssessment.Enums;

namespace StockInsight.Features.Instruments.GetInstrumentAssessment;

public static partial class GetInstrumentAssessment
{
    public sealed record Response(
        AssessmentStatus Status,
        RejectionStage? RejectionStage,
        string? RejectionDetail,
        Decision? LatestDecision,
        IReadOnlyList<HistoryPoint> History);

    public sealed record Decision(
        string PeriodLabel,
        DateOnly PublicationDate,
        GateReason GateReason,
        IReadOnlyList<Condition> Conditions,
        double? Roic,
        double? Wacc,
        double? Headroom,
        double? Roiic,
        double? NormalisedRoic,
        int? DirectionCriteriaMet,
        double? Dilution,
        double? CashConversion,
        double? LeveredBeta,
        bool IsFallbackBeta,
        double RiskFreeRate);

    public sealed record Condition(GateReason Reason, ConditionStatus Status);

    public sealed record HistoryPoint(DateOnly PublicationDate, string PeriodLabel, double? Roic, double? Wacc, GateReason GateReason);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/instruments/{ticker}/assessment", Invoke)
                .WithName(nameof(GetInstrumentAssessment))
                .WithTags(nameof(Instruments));

        private static async Task<Results<Ok<Response>, NotFound>> Invoke(string ticker, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(ticker, cancellationToken) is { } assessment ? TypedResults.Ok(assessment) : TypedResults.NotFound();
    }
}
