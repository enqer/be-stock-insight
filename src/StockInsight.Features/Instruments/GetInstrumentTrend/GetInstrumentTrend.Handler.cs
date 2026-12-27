using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Prices;
using StockInsight.Features.Instruments.GetInstrumentTrend.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentTrend;

public static partial class GetInstrumentTrend
{
    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<Response?> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            if (await sql.QuerySingleOrDefaultAsync<InstrumentRow>(InstrumentRow.Sql, new { Ticker = new Ticker(ticker).Symbol }, cancellationToken) is not { } instrument)
            {
                return null;
            }

            var closes = await sql.QueryAsync<CloseRow>(CloseRow.Sql, new { InstrumentId = instrument.Id }, cancellationToken);
            var trend = PriceTrend.Of([.. closes.Select(x => (x.Date, x.Close))]);
            if (trend is null)
            {
                return new Response(Trend: null, MarketReturnLastMonth: null);
            }

            var parameters = new
            {
                AsOf = trend.AsOf.ToDateTime(TimeOnly.MinValue),
                OldestLatestClose = trend.AsOf.AddDays(-PriceTrend.MaxReferenceAgeDays).ToDateTime(TimeOnly.MinValue),
                MonthAgo = trend.AsOf.AddDays(-PriceTrend.SkippedDays).ToDateTime(TimeOnly.MinValue),
                OldestMonthAgoReference = trend.AsOf.AddDays(-PriceTrend.SkippedDays - PriceTrend.MaxReferenceAgeDays).ToDateTime(TimeOnly.MinValue),
                InstrumentKind = InstrumentKind.Stock,
            };
            var market = await sql.QuerySingleOrDefaultAsync<MarketReturnRow>(MarketReturnRow.Sql, parameters, cancellationToken);
            return new Response(trend, market?.MedianReturn);
        }
    }
}
