using Microsoft.Extensions.Caching.Memory;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Algorithm.Decisions.Gate;
using StockInsight.Domain.Algorithm.Strategy;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Domain.Algorithm.Strategy.Steps;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Decisions.Common;
using StockInsight.Features.Instruments.GetScreenerVerdicts.Models;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Instruments.GetScreenerVerdicts;

public static partial class GetScreenerVerdicts
{
    internal sealed class Handler(DecisionUniverseLoader loader, ISqlRepository sql, IMemoryCache cache, TimeProvider time) : IHandler
    {
        private static readonly TimeSpan _cachedFor = TimeSpan.FromDays(1);

        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var today = MarketTime.Today(time);
            var dataVersion = (await sql.QueryAsync<VerdictsDataVersion>(VerdictsDataVersion.Sql, new { StockKind = InstrumentKind.Stock }, cancellationToken)).Single();
            var cacheKey = (nameof(GetScreenerVerdicts), today, dataVersion.StatementCount, dataVersion.MacroValueCount, dataVersion.StockTickersHash);
            var verdicts = await cache.GetOrCreateAsync(cacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cachedFor;
                return VerdictsOnAsync(today, cancellationToken);
            });
            return verdicts!;
        }

        private async Task<IReadOnlyList<Response>> VerdictsOnAsync(DateOnly today, CancellationToken cancellationToken)
        {
            var universe = await loader.LoadAsync(RiskFreeRateIndicator.TenYearBondYieldCode, onlyTickers: null, knownOn: today, cancellationToken);
            var pricing = new DatePricing(today, universe.ToDictionary(x => x.Ticker, x => x.Prices, StringComparer.Ordinal));
            var snapshot = SnapshotStep.Run(universe, today, StrategyRules.Production, pricing);

            return
            [
                .. snapshot.Companies
                    .OrderBy(x => x.Ticker, StringComparer.Ordinal)
                    .Select(x => new Response(x.Ticker, EntryGate.Evaluate(x.LatestDecision).Reason)),
            ];
        }
    }
}
