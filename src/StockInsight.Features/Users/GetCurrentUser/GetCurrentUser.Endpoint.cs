using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using StockInsight.Features.Common.Endpoints;

namespace StockInsight.Features.Users.GetCurrentUser;

public static partial class GetCurrentUser
{
    public sealed record Response(Guid Id, string UserName, string? Email);

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/me", Invoke)
                .WithName(nameof(GetCurrentUser))
                .WithTags(nameof(Users));

        private static async Task<Ok<Response>> Invoke(ClaimsPrincipal principal, Handler handler, CancellationToken cancellationToken) =>
            TypedResults.Ok(await handler.HandleAsync(principal, cancellationToken));
    }
}
