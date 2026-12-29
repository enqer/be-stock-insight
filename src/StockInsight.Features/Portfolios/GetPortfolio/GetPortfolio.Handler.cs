using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Portfolios.Common.Prices;
using StockInsight.Features.Portfolios.GetPortfolio.Models;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.GetPortfolio;

public static partial class GetPortfolio
{
    internal sealed class Handler(AppDbContext dbContext, ISqlRepository sql, ICurrentUser currentUser) : IHandler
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

            var transactions = portfolio.Transactions.OrderBy(x => x.Date).ThenBy(x => x.Sequence).ToList();
            var instrumentIds = transactions.Where(x => x.InstrumentId is not null).Select(x => x.InstrumentId!.Value).Distinct().ToArray();
            var instruments = (await sql.QueryAsync<InstrumentRow>(InstrumentRow.Sql, new { InstrumentIds = instrumentIds }, cancellationToken))
                .ToDictionary(x => x.Id);
            var latestPrices = (await sql.QueryAsync<LatestPriceRow>(LatestPriceRow.Sql, new { InstrumentIds = instrumentIds }, cancellationToken))
                .ToDictionary(x => x.InstrumentId);

            var valuation = portfolio.ValueAt(latestPrices.ToDictionary(x => x.Key, x => (decimal)x.Value.Close));
            var positions = valuation.Positions
                .Select(x => new Position(
                    x.InstrumentId,
                    instruments[x.InstrumentId].Ticker,
                    instruments[x.InstrumentId].Name,
                    x.Quantity,
                    x.Cost,
                    latestPrices.GetValueOrDefault(x.InstrumentId)?.Date,
                    x.Close,
                    x.Value,
                    x.Profit))
                .ToList();

            return TypedResults.Ok(new Response(
                portfolio.Id,
                portfolio.Name,
                valuation.Cash,
                valuation.NetDeposits,
                valuation.Value,
                valuation.Profit,
                positions,
                [.. transactions.Select(x => EntryOf(x, x.InstrumentId is { } instrumentId ? instruments[instrumentId] : null))]));
        }

        private static TransactionEntry EntryOf(Transaction transaction, InstrumentRow? instrument) =>
            new(
                transaction.Id,
                transaction.Date,
                transaction.Kind,
                instrument?.Ticker,
                transaction.Quantity,
                transaction.Price,
                transaction.Amount,
                transaction.Fee,
                transaction.SplitOldShares,
                transaction.SplitNewShares);
    }
}
