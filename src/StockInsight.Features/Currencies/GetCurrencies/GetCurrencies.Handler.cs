using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Currencies.Common;
using StockInsight.Features.Currencies.GetCurrencies.Models;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Currencies.GetCurrencies;

public static partial class GetCurrencies
{
    internal sealed class Handler(ISqlRepository sql, TimeProvider time) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var yearAgo = MarketTime.Today(time).AddYears(-1).ToDateTime(TimeOnly.MinValue);
            var parameters = new { InstrumentKind = InstrumentKind.Currency, YearAgo = yearAgo };
            var rows = await sql.QueryAsync<CurrencyRow>(CurrencyRow.Sql, parameters, cancellationToken);
            return rows
                .Select(x => new Response(
                    x.Id, x.Ticker, CurrencyTicker.CodeOf(x.Ticker), x.Name, x.Date, x.Rate, x.PreviousRate, x.RecentRates ?? []))
                .ToList();
        }
    }
}
