using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.AddCashFlow;

public static partial class AddCashFlow
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider time) : IHandler
    {
        public async Task<Results<NoContent, NotFound, ProblemHttpResult>> HandleAsync(
            Guid portfolioId, Request request, CancellationToken cancellationToken)
        {
            var latestLocalDateAnywhere = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime).AddDays(1);
            if (request.Date > latestLocalDateAnywhere)
            {
                return TypedResults.Problem($"date {request.Date:yyyy-MM-dd} is in the future", statusCode: StatusCodes.Status400BadRequest);
            }

            await using var databaseTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var portfolio = await LoadLockedAsync(portfolioId, cancellationToken);
            if (portfolio is null)
            {
                return TypedResults.NotFound();
            }

            try
            {
                Record(portfolio, request);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await databaseTransaction.CommitAsync(cancellationToken);
            return TypedResults.NoContent();
        }

        private static void Record(Portfolio portfolio, Request request)
        {
            switch (request.Direction)
            {
                case Direction.Deposit:
                    portfolio.Deposit(request.Date, request.Amount, request.RequestId);
                    break;
                case Direction.Withdrawal:
                    portfolio.Withdraw(request.Date, request.Amount, request.RequestId);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(request), request.Direction, "unknown cash flow direction");
            }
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
