using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.DeletePortfolio;

public static partial class DeletePortfolio
{
    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapDelete("/portfolios/{portfolioId:guid}", Invoke)
                .WithName(nameof(DeletePortfolio))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<NoContent, NotFound>> Invoke(Guid portfolioId, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, cancellationToken);
    }
}
