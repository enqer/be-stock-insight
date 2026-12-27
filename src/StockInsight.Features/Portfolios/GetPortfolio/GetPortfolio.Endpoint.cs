using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.GetPortfolio;

public static partial class GetPortfolio
{
    public sealed record Response(
        Guid Id,
        string Name,
        decimal Cash,
        decimal NetDeposits,
        decimal? Value,
        decimal? Profit,
        IReadOnlyList<Position> Positions,
        IReadOnlyList<TransactionEntry> Transactions);

    public sealed record Position(
        Guid InstrumentId,
        string Ticker,
        string Name,
        decimal Quantity,
        decimal Cost,
        DateOnly? PriceDate,
        decimal? Close,
        decimal? Value,
        decimal? Profit);

    public sealed record TransactionEntry(
        Guid Id,
        DateOnly Date,
        TransactionKind Kind,
        string? Ticker,
        decimal? Quantity,
        decimal? Price,
        decimal Amount,
        decimal Fee,
        int? SplitOldShares,
        int? SplitNewShares);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/portfolios/{portfolioId:guid}", Invoke)
                .WithName(nameof(GetPortfolio))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<Ok<Response>, NotFound>> Invoke(Guid portfolioId, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, cancellationToken);
    }
}
