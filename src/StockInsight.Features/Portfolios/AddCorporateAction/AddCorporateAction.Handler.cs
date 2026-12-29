using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.AddCorporateAction;

public static partial class AddCorporateAction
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

            if (await StockIdAsync(request.Ticker, cancellationToken) is not { } stockId)
            {
                return TypedResults.Problem($"no stock with ticker '{request.Ticker}'", statusCode: StatusCodes.Status400BadRequest);
            }

            await using var databaseTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var portfolio = await LoadLockedAsync(portfolioId, cancellationToken);
            if (portfolio is null)
            {
                return TypedResults.NotFound();
            }

            try
            {
                Record(portfolio, stockId, request);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await databaseTransaction.CommitAsync(cancellationToken);
            return TypedResults.NoContent();
        }

        private async Task<Guid?> StockIdAsync(string ticker, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(ticker))
            {
                return null;
            }

            var symbol = new Ticker(ticker);
            return await dbContext.Instruments
                .Where(x => x.Kind == InstrumentKind.Stock && x.Ticker == symbol)
                .Select(x => (Guid?)x.Id)
                .SingleOrDefaultAsync(cancellationToken);
        }

        private static void Record(Portfolio portfolio, Guid stockId, Request request)
        {
            switch (request.Kind)
            {
                case Kind.Dividend:
                    portfolio.ReceiveDividend(
                        request.Date,
                        stockId,
                        request.Amount ?? throw new ArgumentException("a dividend needs an amount", nameof(request)),
                        request.RequestId);
                    break;
                case Kind.Split:
                    portfolio.SplitShares(
                        request.Date,
                        stockId,
                        request.OldShares ?? throw new ArgumentException("a split needs the number of old shares", nameof(request)),
                        request.NewShares ?? throw new ArgumentException("a split needs the number of new shares", nameof(request)),
                        request.RequestId);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(request), request.Kind, "unknown corporate action");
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
