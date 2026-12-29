using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Companies.GetCompanyNames;

public static partial class GetCompanyNames
{
    public sealed record Response(string Ticker, string Name);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/companies/names", Invoke)
                .WithName(nameof(GetCompanyNames))
                .WithTags(nameof(Companies));

        private static async Task<Ok<IReadOnlyList<Response>>> Invoke(Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(cancellationToken));
    }
}
