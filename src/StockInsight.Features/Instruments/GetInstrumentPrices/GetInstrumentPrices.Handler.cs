using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.GetInstrumentPrices.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentPrices;

public static partial class GetInstrumentPrices
{
    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<IReadOnlyList<Response>?> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            if (await sql.QuerySingleOrDefaultAsync<InstrumentRow>(InstrumentRow.Sql, new { Ticker = new Ticker(ticker).Symbol }, cancellationToken) is not { } instrument)
            {
                return null;
            }

            var rows = await sql.QueryAsync<PriceRow>(PriceRow.Sql, new { InstrumentId = instrument.Id }, cancellationToken);
            return rows.Select(x => new Response(x.Date, x.Close, x.Volume)).ToList();
        }
    }
}
