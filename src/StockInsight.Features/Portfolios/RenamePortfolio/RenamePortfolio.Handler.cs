using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.RenamePortfolio;

public static partial class RenamePortfolio
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<Results<NoContent, NotFound, ProblemHttpResult>> HandleAsync(
            Guid portfolioId, Request request, CancellationToken cancellationToken)
        {
            var portfolio = await dbContext.Portfolios
                .SingleOrDefaultAsync(x => x.Id == portfolioId && x.OwnerId == currentUser.Id && x.DeletedAt == null, cancellationToken);
            if (portfolio is null)
            {
                return TypedResults.NotFound();
            }

            try
            {
                portfolio.Rename(request.Name);
            }
            catch (ArgumentException exception)
            {
                return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return TypedResults.NoContent();
        }
    }
}
