using System.Security.Claims;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Infrastructure.Identity;

namespace StockInsight.Features.Common.Users;

internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id => httpContextAccessor.HttpContext switch
    {
        null => User.SystemId,
        { User: { Identity.IsAuthenticated: true } principal } =>
            Guid.Parse(principal.FindFirstValue(IdentityClaims.Subject) ?? throw new InvalidOperationException("authenticated request has no 'sub' claim")),
        _ => throw new InvalidOperationException("request is not authenticated"),
    };
}
