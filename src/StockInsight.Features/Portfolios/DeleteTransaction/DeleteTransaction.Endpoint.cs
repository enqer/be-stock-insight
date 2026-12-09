using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.DeleteTransaction;

public static partial class DeleteTransaction
{
    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapDelete("/portfolios/{portfolioId:guid}/transactions/{transactionId:guid}", Invoke)
                .WithName(nameof(DeleteTransaction))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Invoke(
            Guid portfolioId, Guid transactionId, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, transactionId, cancellationToken);
    }
}
