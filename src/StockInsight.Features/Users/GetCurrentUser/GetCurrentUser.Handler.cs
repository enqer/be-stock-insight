using System.Security.Claims;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Common.Users;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Users.GetCurrentUser;

public static partial class GetCurrentUser
{
    internal sealed class Handler(AppDbContext dbContext, TimeProvider time) : IHandler
    {
        public async Task<Response> HandleAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
        {
            var id = Guid.Parse(RequiredClaim(principal, IdentityClaims.Subject));
            var userName = RequiredClaim(principal, IdentityClaims.UserName);
            var email = principal.FindFirstValue(IdentityClaims.Email);

            var user = await dbContext.Users.FindAsync([id], cancellationToken);
            if (user is null)
            {
                user = User.Create(id, userName, email, time.GetUtcNow());
                dbContext.Users.Add(user);
            }
            else
            {
                user.UpdateProfile(userName, email);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return new Response(user.Id, user.UserName, user.Email);
        }

        private static string RequiredClaim(ClaimsPrincipal principal, string type) =>
            principal.FindFirstValue(type) ?? throw new InvalidOperationException($"token has no '{type}' claim");
    }
}
