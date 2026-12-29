using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Enums;

namespace StockInsight.Features.Portfolios.GetModelPortfolioDecisions;

public static partial class GetModelPortfolioDecisions
{
    public sealed record Response(
        DateOnly DecisionDate,
        DateOnly ExecutedOn,
        IReadOnlyList<ReasonCount> Verdicts,
        IReadOnlyList<RankedCompany> Ranking,
        NoRankingReason? NoRankingReason,
        IReadOnlyList<Trade> Trades);

    public sealed record ReasonCount(GateReason Reason, int Count);

    public sealed record RankedCompany(
        int Position,
        string Ticker,
        string Name,
        double Score,
        double HeadroomPercentile,
        double RoiicPercentile,
        double CashConversionPercentile);

    public sealed record Trade(
        string Ticker,
        string Name,
        TransactionKind Kind,
        TradePurpose Purpose,
        decimal Quantity,
        decimal Price,
        decimal Amount,
        GateReason? Reason,
        int? RankPosition,
        decimal? RealizedProfit,
        double? RealizedReturn);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/model-portfolio/decisions", Invoke)
                .WithName(nameof(GetModelPortfolioDecisions))
                .WithTags(nameof(Portfolios));

        private static async Task<Ok<IReadOnlyList<Response>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
