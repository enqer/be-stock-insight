using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.GetPortfolios;

public static partial class GetPortfolios
{
    public sealed record Response(Guid Id, string Name, decimal Cash, decimal NetDeposits, decimal? Value, decimal? Profit, int PositionCount);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/portfolios", Invoke)
                .WithName(nameof(GetPortfolios))
                .WithTags(nameof(Portfolios));

        private static async Task<Ok<IReadOnlyList<Response>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
