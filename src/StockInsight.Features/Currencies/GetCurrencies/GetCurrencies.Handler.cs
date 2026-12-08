using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Currencies.GetCurrencies.Models;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Currencies.GetCurrencies;

public static partial class GetCurrencies
{
    internal sealed class Handler(ISqlRepository sql, TimeProvider time) : IHandler
    {
        private const string QuoteCurrency = "PLN";

        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var yearAgo = MarketTime.Today(time).AddYears(-1).ToDateTime(TimeOnly.MinValue);
            var parameters = new { InstrumentKind = InstrumentKind.Currency, YearAgo = yearAgo };
            var rows = await sql.QueryAsync<CurrencyRow>(CurrencyRow.Sql, parameters, cancellationToken);
            return rows
                .Select(x => new Response(
                    x.Id, x.Ticker, x.Ticker[..^QuoteCurrency.Length], x.Name, x.Date, x.Rate, x.PreviousRate, x.RecentRates ?? []))
                .ToList();
        }
    }
}
