using System.ComponentModel.DataAnnotations;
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
        [Required] Side Side,
        [Required] DateOnly Date,
        [Required] string Ticker,
        [Required] decimal Quantity,
        [Required] decimal Price,
        [Required] decimal Fee);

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
