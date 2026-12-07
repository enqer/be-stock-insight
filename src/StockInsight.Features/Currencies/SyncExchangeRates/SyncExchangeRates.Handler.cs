using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Providers.ExchangeRates;
using StockInsight.Infrastructure.Providers.ExchangeRates.Models;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Currencies.SyncExchangeRates;

public static partial class SyncExchangeRates
{
    internal sealed class Handler(AppDbContext dbContext, IExchangeRateProvider provider, TimeProvider time, ILogger<Handler> logger) : IHandler
    {
        private const string QuoteCurrency = "PLN";
        private static readonly DateOnly FirstTableDate = new(2002, 1, 2);

        public async Task HandleAsync(CancellationToken cancellationToken)
        {
            var today = MarketTime.Today(time);
            var latestTable = await provider.FetchLatestTableAsync(cancellationToken);
            var instrumentByCode = await CurrencyInstrumentsAsync(latestTable.Rates, cancellationToken);
            var firstMissingDayByCode = await FirstMissingDayByCodeAsync(instrumentByCode, cancellationToken);

            var added = 0;
            for (var yearStart = firstMissingDayByCode.Values.Min(); yearStart <= today; yearStart = yearStart.AddYears(1))
            {
                var yearEnd = Min(yearStart.AddYears(1).AddDays(-1), today);
                var tables = await provider.FetchTablesAsync(yearStart, yearEnd, cancellationToken);
                added += AddMissingRates(tables, instrumentByCode, firstMissingDayByCode);
                await dbContext.SaveChangesAsync(cancellationToken);
                dbContext.ChangeTracker.Clear();
            }

            logger.LogInformation("Exchange rates: {Currencies} currencies of table A, {Added} new daily rates", instrumentByCode.Count, added);
        }

        private async Task<Dictionary<string, Instrument>> CurrencyInstrumentsAsync(IReadOnlyList<ExchangeRateDto> rates, CancellationToken cancellationToken)
        {
            var stored = await dbContext.Instruments
                .Where(x => x.Kind == InstrumentKind.Currency)
                .ToDictionaryAsync(x => x.Ticker.Symbol, cancellationToken);
            var instrumentByCode = new Dictionary<string, Instrument>(StringComparer.Ordinal);
            foreach (var rate in rates)
            {
                var ticker = new Ticker(rate.Code + QuoteCurrency);
                if (stored.TryGetValue(ticker.Symbol, out var instrument))
                {
                    instrument.Rename(ticker, rate.Name);
                }
                else
                {
                    instrument = Instrument.Currency(ticker, rate.Name);
                    dbContext.Instruments.Add(instrument);
                }

                instrumentByCode[rate.Code] = instrument;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return instrumentByCode;
        }

        private async Task<Dictionary<string, DateOnly>> FirstMissingDayByCodeAsync(
            IReadOnlyDictionary<string, Instrument> instrumentByCode, CancellationToken cancellationToken)
        {
            var instrumentIds = instrumentByCode.Values.Select(x => x.Id).ToList();
            var lastStoredDayByInstrumentId = await dbContext.DailyPrices
                .Where(x => instrumentIds.Contains(x.InstrumentId))
                .GroupBy(x => x.InstrumentId)
                .Select(x => new { InstrumentId = x.Key, LastDay = x.Max(y => y.Date) })
                .ToDictionaryAsync(x => x.InstrumentId, x => x.LastDay, cancellationToken);
            return instrumentByCode.ToDictionary(
                x => x.Key,
                x => lastStoredDayByInstrumentId.TryGetValue(x.Value.Id, out var lastDay) ? lastDay.AddDays(1) : FirstTableDate,
                StringComparer.Ordinal);
        }

        private int AddMissingRates(
            IReadOnlyList<ExchangeRateTableDto> tables,
            IReadOnlyDictionary<string, Instrument> instrumentByCode,
            IReadOnlyDictionary<string, DateOnly> firstMissingDayByCode)
        {
            var added = 0;
            foreach (var table in tables)
            {
                foreach (var rate in table.Rates)
                {
                    if (instrumentByCode.TryGetValue(rate.Code, out var instrument) && table.EffectiveDate >= firstMissingDayByCode[rate.Code])
                    {
                        dbContext.DailyPrices.Add(DailyPrice.Create(instrument.Id, table.EffectiveDate, rate.Mid, volume: null));
                        added++;
                    }
                }
            }

            return added;
        }

        private static DateOnly Min(DateOnly first, DateOnly second) => first < second ? first : second;
    }
}
