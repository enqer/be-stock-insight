using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.DeletePortfolio;

public static partial class DeletePortfolio
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<Results<NoContent, NotFound>> HandleAsync(Guid portfolioId, CancellationToken cancellationToken)
        {
            var portfolio = await dbContext.Portfolios
                .SingleOrDefaultAsync(x => x.Id == portfolioId && x.OwnerId == currentUser.Id && x.DeletedAt == null, cancellationToken);
            if (portfolio is null)
            {
                return TypedResults.NotFound();
            }

            dbContext.Portfolios.Remove(portfolio);
            await dbContext.SaveChangesAsync(cancellationToken);
            return TypedResults.NoContent();
        }
    }
}
