using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Companies.GetCompanyNames.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Companies.GetCompanyNames;

public static partial class GetCompanyNames
{
    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken) =>
        [
            .. (await sql.QueryAsync<CompanyNameRow>(CompanyNameRow.Sql, new { InstrumentKind = InstrumentKind.Stock }, cancellationToken))
                .Select(x => new Response(x.Ticker, x.Name)),
        ];
    }
}
