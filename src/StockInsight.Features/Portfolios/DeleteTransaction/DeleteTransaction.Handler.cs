using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.DeleteTransaction;

public static partial class DeleteTransaction
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<Results<NoContent, NotFound, ProblemHttpResult>> HandleAsync(
            Guid portfolioId, Guid transactionId, CancellationToken cancellationToken)
        {
            await using var databaseTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var portfolio = await LoadLockedAsync(portfolioId, cancellationToken);
            if (portfolio is null || portfolio.Transactions.All(x => x.Id != transactionId))
            {
                return TypedResults.NotFound();
            }

            try
            {
                portfolio.DeleteTransaction(transactionId);
            }
            catch (InvalidOperationException exception)
            {
                return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await databaseTransaction.CommitAsync(cancellationToken);
            return TypedResults.NoContent();
        }

        private async Task<Portfolio?> LoadLockedAsync(Guid portfolioId, CancellationToken cancellationToken)
        {
            await dbContext.Database.ExecuteSqlAsync($"SELECT 1 FROM portfolios WHERE id = {portfolioId} FOR UPDATE", cancellationToken);
            return await dbContext.Portfolios
                .Include(x => x.Transactions)
                .SingleOrDefaultAsync(x => x.Id == portfolioId && x.OwnerId == currentUser.Id && x.DeletedAt == null, cancellationToken);
        }
    }
}
