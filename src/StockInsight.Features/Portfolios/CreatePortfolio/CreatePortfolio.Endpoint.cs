using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.CreatePortfolio;

public static partial class CreatePortfolio
{
    public sealed record Request([property: JsonRequired] string Name);

    public sealed record Response(Guid Id);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/portfolios", Invoke)
                .WithName(nameof(CreatePortfolio))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<Created<Response>, ProblemHttpResult>> Invoke(
            Request request, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(request, cancellationToken);
    }
}
