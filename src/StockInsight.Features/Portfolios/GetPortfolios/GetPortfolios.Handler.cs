using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.GetPortfolios;

public static partial class GetPortfolios
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken) =>
            await dbContext.Portfolios
                .Where(x => x.OwnerId == currentUser.Id && x.DeletedAt == null)
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Select(x => new Response(x.Id, x.Name))
                .ToListAsync(cancellationToken);
    }
}
