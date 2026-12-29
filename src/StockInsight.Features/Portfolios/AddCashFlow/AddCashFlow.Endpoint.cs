using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.AddCashFlow;

public static partial class AddCashFlow
{
    public enum Direction
    {
        Deposit = 1,
        Withdrawal = 2,
    }

    public sealed record Request(
        [property: JsonRequired] Direction Direction,
        [property: JsonRequired] DateOnly Date,
        [property: JsonRequired] decimal Amount,
        Guid? RequestId = null);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/portfolios/{portfolioId:guid}/cash-flows", Invoke)
                .WithName(nameof(AddCashFlow))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Invoke(
            Guid portfolioId, Request request, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, request, cancellationToken);
    }
}
