using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Portfolios.GetPortfolios.Models;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.GetPortfolios;

public static partial class GetPortfolios
{
    internal sealed class Handler(ISqlRepository sql, ICurrentUser currentUser) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken) =>
        [
            .. (await sql.QueryAsync<PortfolioRow>(PortfolioRow.Sql, new { OwnerId = currentUser.Id }, cancellationToken))
                .Select(x => new Response(x.Id, x.Name)),
        ];
    }
}
