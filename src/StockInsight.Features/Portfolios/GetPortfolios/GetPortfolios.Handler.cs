using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Portfolios.Common.Prices;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.GetPortfolios;

public static partial class GetPortfolios
{
    internal sealed class Handler(AppDbContext dbContext, ISqlRepository sql, ICurrentUser currentUser) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var portfolios = await dbContext.Portfolios
                .AsNoTracking()
                .Include(x => x.Transactions)
                .Where(x => x.OwnerId == currentUser.Id && x.DeletedAt == null)
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);
            var heldIds = portfolios.SelectMany(x => x.Holdings().Positions.Keys).Distinct().ToArray();
            var latestCloses = (await sql.QueryAsync<LatestPriceRow>(LatestPriceRow.Sql, new { InstrumentIds = heldIds }, cancellationToken))
                .ToDictionary(x => x.InstrumentId, x => (decimal)x.Close);

            return
            [
                .. portfolios.Select(x =>
                {
                    var valuation = x.ValueAt(latestCloses);
                    return new Response(x.Id, x.Name, valuation.Cash, valuation.NetDeposits, valuation.Value, valuation.Profit, valuation.Positions.Count);
                }),
            ];
        }
    }
}
