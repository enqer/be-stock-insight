using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.AddTrade;

public static partial class AddTrade
{
    public enum Side
    {
        Buy = 1,
        Sell = 2,
    }

    public sealed record Request(
        [property: JsonRequired] Side Side,
        [property: JsonRequired] DateOnly Date,
        [property: JsonRequired] string Ticker,
        [property: JsonRequired] decimal Quantity,
        [property: JsonRequired] decimal Price,
        [property: JsonRequired] decimal Fee,
        Guid? RequestId = null);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/portfolios/{portfolioId:guid}/trades", Invoke)
                .WithName(nameof(AddTrade))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Invoke(
            Guid portfolioId, Request request, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, request, cancellationToken);
    }
}
