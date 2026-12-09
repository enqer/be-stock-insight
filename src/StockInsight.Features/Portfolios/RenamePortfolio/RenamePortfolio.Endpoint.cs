using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.RenamePortfolio;

public static partial class RenamePortfolio
{
    public sealed record Request([property: JsonRequired] string Name);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPatch("/portfolios/{portfolioId:guid}", Invoke)
                .WithName(nameof(RenamePortfolio))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Invoke(
            Guid portfolioId, Request request, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, request, cancellationToken);
    }
}
