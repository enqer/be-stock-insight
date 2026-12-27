using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.GetPortfolio;

public static partial class GetPortfolio
{
    internal sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser) : IHandler
    {
        public async Task<Results<Ok<Response>, NotFound>> HandleAsync(Guid portfolioId, CancellationToken cancellationToken)
        {
            var portfolio = await dbContext.Portfolios
                .AsNoTracking()
                .Include(x => x.Transactions)
                .SingleOrDefaultAsync(x => x.Id == portfolioId && x.OwnerId == currentUser.Id && x.DeletedAt == null, cancellationToken);
            if (portfolio is null)
            {
                return TypedResults.NotFound();
            }

            var transactions = portfolio.Transactions.OrderBy(x => x.Date).ThenBy(x => x.CreatedAt).ThenBy(x => x.Id).ToList();
            var instrumentIds = transactions.Where(x => x.InstrumentId is not null).Select(x => x.InstrumentId!.Value).Distinct().ToList();
            var instruments = await dbContext.Instruments
                .Where(x => instrumentIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken);
            var latestPrices = await dbContext.DailyPrices
                .Where(x => instrumentIds.Contains(x.InstrumentId))
                .GroupBy(x => x.InstrumentId)
                .Select(x => x.OrderByDescending(y => y.Date).First())
                .ToDictionaryAsync(x => x.InstrumentId, cancellationToken);

            var holdings = portfolio.Holdings();
            var costBasis = portfolio.CostBasis();
            var positions = holdings.Positions
                .Select(x => PositionOf(instruments[x.Key], x.Value, costBasis[x.Key], latestPrices.GetValueOrDefault(x.Key)))
                .ToList();
            var netDeposits = transactions.Sum(NetDepositOf);
            decimal? value = positions.All(x => x.Value is not null) ? holdings.Cash + positions.Sum(x => x.Value!.Value) : null;

            return TypedResults.Ok(new Response(
                portfolio.Id,
                portfolio.Name,
                holdings.Cash,
                netDeposits,
                value,
                value - netDeposits,
                positions,
                [.. transactions.Select(x => EntryOf(x, x.InstrumentId is { } instrumentId ? instruments[instrumentId] : null))]));
        }

        private static Position PositionOf(Instrument instrument, decimal quantity, decimal costBasis, DailyPrice? latestPrice)
        {
            decimal? close = latestPrice is null ? null : (decimal)latestPrice.Close;
            decimal? value = close is { } knownClose
                ? Math.Round(quantity * knownClose, Transaction.MoneyDecimals, MidpointRounding.AwayFromZero)
                : null;
            var cost = Math.Round(costBasis, Transaction.MoneyDecimals, MidpointRounding.AwayFromZero);
            return new Position(instrument.Id, instrument.Ticker.Symbol, instrument.Name, quantity, cost, latestPrice?.Date, close, value, value - cost);
        }

        private static decimal NetDepositOf(Transaction transaction) => transaction.Kind switch
        {
            TransactionKind.Deposit => transaction.Amount,
            TransactionKind.Withdrawal => -transaction.Amount,
            _ => 0m,
        };

        private static TransactionEntry EntryOf(Transaction transaction, Instrument? instrument) =>
            new(
                transaction.Id,
                transaction.Date,
                transaction.Kind,
                instrument?.Ticker.Symbol,
                transaction.Quantity,
                transaction.Price,
                transaction.Amount,
                transaction.Fee,
                transaction.SplitOldShares,
                transaction.SplitNewShares);
    }
}
