using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StockInsight.Domain.Aggregates.DecisionRuns;
using StockInsight.Domain.Aggregates.DecisionRuns.Models;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Decisions.Gate;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Algorithm.Strategy;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Domain.Algorithm.Strategy.Ranking.Models;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Decisions.Common;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Portfolios.RunSystemPortfolio;

public static partial class RunSystemPortfolio
{
    public const string PortfolioName = "Portfel modelowy";
    public const decimal StartingCapital = 100_000m;

    internal sealed class Handler(AppDbContext dbContext, DecisionUniverseLoader loader, TimeProvider time, ILogger<Handler> logger) : IHandler
    {
        public async Task HandleAsync(CancellationToken cancellationToken)
        {
            var today = MarketTime.Today(time);
            var portfolio = await dbContext.Portfolios.Include(x => x.Transactions).SingleOrDefaultAsync(x => x.Kind == PortfolioKind.System, cancellationToken);
            if (portfolio is { DeletedAt: not null })
            {
                logger.LogWarning("The system portfolio was deleted on {DeletedAt}; it no longer trades", portfolio.DeletedAt);
                return;
            }

            var lastDecisionDate = portfolio is null ? null : await LastDecisionDateAsync(portfolio.Id, cancellationToken);
            var pendingDecisionDates = lastDecisionDate is { } last
                ? DecisionCalendar.Quarterly(last.AddDays(1), today)
                : [MostRecentDecisionDate(today)];

            foreach (var date in pendingDecisionDates)
            {
                if (await FirstClosedSessionOnOrAfterAsync(date, today, cancellationToken) is not { } executedOn)
                {
                    logger.LogInformation("No session on or after {DecisionDate} yet; the system portfolio waits for prices", date);
                    return;
                }

                if (!await SessionHasStockPricesAsync(executedOn, cancellationToken))
                {
                    logger.LogInformation("Session {ExecutedOn} has no stock prices yet; the system portfolio waits for prices", executedOn);
                    return;
                }

                portfolio ??= Open(date);
                var run = await DecideAsync(portfolio, date, executedOn, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogInformation(
                    "System portfolio decided for {DecisionDate}, executed on {ExecutedOn}: {Ranked} ranked, {Positions} positions held",
                    date, executedOn, run.Ranking.Count, portfolio.Holdings().Positions.Count);
            }
        }

        private static DateOnly MostRecentDecisionDate(DateOnly today) => DecisionCalendar.Quarterly(today.AddYears(-1), today)[^1];

        private Task<DateOnly?> LastDecisionDateAsync(Guid portfolioId, CancellationToken cancellationToken) =>
            dbContext.DecisionRuns.Where(x => x.PortfolioId == portfolioId).MaxAsync(x => (DateOnly?)x.DecisionDate, cancellationToken);

        private Portfolio Open(DateOnly date)
        {
            var portfolio = Portfolio.Create(PortfolioName, PortfolioKind.System);
            portfolio.Deposit(date, StartingCapital);
            dbContext.Portfolios.Add(portfolio);
            return portfolio;
        }

        private async Task<DecisionRun> DecideAsync(Portfolio portfolio, DateOnly date, DateOnly executedOn, CancellationToken cancellationToken)
        {
            var instrumentIdByTicker = await dbContext.Instruments.AsNoTracking()
                .Where(x => x.Kind == InstrumentKind.Stock)
                .ToDictionaryAsync(x => x.Ticker.Symbol, x => x.Id, StringComparer.Ordinal, cancellationToken);
            var tickerByInstrumentId = instrumentIdByTicker.ToDictionary(x => x.Value, x => x.Key);
            var universe = await loader.LoadAsync(RiskFreeRateIndicator.NbpReferenceRateCode, onlyTickers: null, knownOn: date, cancellationToken);
            var heldBeforeTrading = portfolio.Holdings().Positions.Keys.ToList();
            var pricesByTicker = await PricesOfUniverseAndHoldingsAsync(universe, heldBeforeTrading, tickerByInstrumentId, date, cancellationToken);

            var book = new PortfolioStrategyBook(portfolio, instrumentIdByTicker);
            var day = StrategyDay.Run(universe, pricesByTicker, book, StrategyRules.Production, decisionDate: date, executionSession: executedOn);

            var verdicts = Verdicts(day.Snapshot, heldBeforeTrading, instrumentIdByTicker, tickerByInstrumentId);
            var ranking = Ranking(day.Ranked ?? [], instrumentIdByTicker);
            var run = DecisionRun.Record(portfolio.Id, date, executedOn, verdicts, ranking);
            dbContext.DecisionRuns.Add(run);
            return run;
        }

        private async Task<Dictionary<string, PriceSeries>> PricesOfUniverseAndHoldingsAsync(
            IReadOnlyList<AcceptedCompany> universe,
            IReadOnlyList<Guid> held,
            IReadOnlyDictionary<Guid, string> tickerByInstrumentId,
            DateOnly date,
            CancellationToken cancellationToken)
        {
            var pricesByTicker = universe.ToDictionary(x => x.Ticker, x => x.Prices, StringComparer.Ordinal);
            var heldOutsideUniverse = held.Where(x => !pricesByTicker.ContainsKey(tickerByInstrumentId[x])).ToList();
            foreach (var instrumentId in heldOutsideUniverse)
            {
                var ticker = tickerByInstrumentId[instrumentId];
                logger.LogWarning("Held {Ticker} is outside the decision universe on {DecisionDate}; it is sold if it has a trade price", ticker, date);
                pricesByTicker[ticker] = await loader.ReadPricesAsync(instrumentId, cancellationToken);
            }

            return pricesByTicker;
        }

        private static List<VerdictInput> Verdicts(
            MarketSnapshot snapshot,
            IReadOnlyList<Guid> heldBeforeTrading,
            IReadOnlyDictionary<string, Guid> instrumentIdByTicker,
            IReadOnlyDictionary<Guid, string> tickerByInstrumentId)
        {
            var evaluated = snapshot.Companies.Select(x => new VerdictInput(
                instrumentIdByTicker[x.Ticker],
                EntryGate.Evaluate(x.LatestDecision).Reason.ToString(),
                x.LatestDecision.PeriodEnd));
            var heldOutsideUniverse = heldBeforeTrading
                .Where(x => !snapshot.TryGet(tickerByInstrumentId[x], out _))
                .Select(x => new VerdictInput(x, nameof(GateReason.OutsideUniverse), PeriodEnd: null));
            return [.. evaluated, .. heldOutsideUniverse];
        }

        private static List<RankingInput> Ranking(IReadOnlyList<RankedCandidate> ranked, IReadOnlyDictionary<string, Guid> instrumentIdByTicker) =>
        [
            .. ranked.Select(x => new RankingInput(
                instrumentIdByTicker[x.Ticker], x.Score, x.HeadroomPercentile, x.RoiicPercentile, x.CashConversionPercentile)),
        ];

        private Task<bool> SessionHasStockPricesAsync(DateOnly session, CancellationToken cancellationToken) =>
            dbContext.DailyPrices.AnyAsync(
                x => x.Date == session && dbContext.Instruments.Any(y => y.Id == x.InstrumentId && y.Kind == InstrumentKind.Stock),
                cancellationToken);

        private Task<DateOnly?> FirstClosedSessionOnOrAfterAsync(DateOnly date, DateOnly today, CancellationToken cancellationToken)
        {
            var betaIndexTicker = new Ticker(MarketConstants.BetaIndexTicker);
            var sessionCalendar = dbContext.DailyPrices
                .Where(x => dbContext.Instruments.Any(y => y.Id == x.InstrumentId && y.Ticker == betaIndexTicker));
            var closedSessionsFromDate = sessionCalendar.Where(x => x.Date >= date && x.Date < today);
            return closedSessionsFromDate.MinAsync(x => (DateOnly?)x.Date, cancellationToken);
        }
    }
}
