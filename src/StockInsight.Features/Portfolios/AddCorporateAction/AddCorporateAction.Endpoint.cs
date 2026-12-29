using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Portfolios.AddCorporateAction;

public static partial class AddCorporateAction
{
    public enum Kind
    {
        Dividend = 1,
        Split = 2,
    }

    public sealed record Request(
        [property: JsonRequired] Kind Kind,
        [property: JsonRequired] DateOnly Date,
        [property: JsonRequired] string Ticker,
        decimal? Amount,
        int? OldShares,
        int? NewShares,
        Guid? RequestId = null);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/portfolios/{portfolioId:guid}/corporate-actions", Invoke)
                .WithName(nameof(AddCorporateAction))
                .WithTags(nameof(Portfolios));

        private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Invoke(
            Guid portfolioId, Request request, Handler handler, CancellationToken cancellationToken) =>
            await handler.HandleAsync(portfolioId, request, cancellationToken);
    }
}
