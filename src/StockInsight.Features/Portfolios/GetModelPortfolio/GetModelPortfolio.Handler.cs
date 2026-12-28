using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Strategy;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Portfolios.Common.Sessions;
using StockInsight.Features.Portfolios.GetModelPortfolio.Models;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Features.Portfolios.GetModelPortfolio;

public static partial class GetModelPortfolio
{
    internal sealed class Handler(AppDbContext dbContext, ISqlRepository sql, TimeProvider time) : IHandler
    {
        public async Task<Response> HandleAsync(CancellationToken cancellationToken)
        {
            var today = MarketTime.Today(time);
            var rules = StrategyRules.Production;
            var portfolio = await dbContext.Portfolios
                .AsNoTracking()
                .Include(x => x.Transactions)
                .SingleOrDefaultAsync(x => x.OwnerId == User.SystemId && x.DeletedAt == null, cancellationToken);
            if (portfolio is null)
            {
                var startDecisionDate = (await sql.QuerySingleOrDefaultAsync<LatestClosedStockSessionRow>(
                    LatestClosedStockSessionRow.Sql, new { InstrumentKind = InstrumentKind.Stock, Today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken))?.Date;
                return new Response(
                    startDecisionDate ?? today,
                    NextDecisionPending: startDecisionDate is not null,
                    rules.TargetPositions,
                    rules.RebalanceLowerBand,
                    rules.RebalanceUpperBand,
                    rules.CostBasisPoints,
                    RunSystemPortfolio.RunSystemPortfolio.StartingCapital,
                    startDecisionDate,
                    Summary: null,
                    Positions: [],
                    Curve: []);
            }

            var startedOn = portfolio.Transactions.Min(x => x.Date);
            var tradedIds = portfolio.Transactions.Where(x => x.InstrumentId is not null).Select(x => x.InstrumentId!.Value).Distinct().ToArray();
            var instruments = await sql.QueryAsync<InstrumentRow>(
                InstrumentRow.Sql, new { InstrumentIds = tradedIds, BenchmarkTicker = MarketConstants.BetaIndexTicker }, cancellationToken);
            var benchmarkId = instruments.SingleOrDefault(x => x.Ticker == MarketConstants.BetaIndexTicker)?.Id;
            var prices = await sql.QueryAsync<PriceRow>(
                PriceRow.Sql, new { InstrumentIds = instruments.Select(x => x.Id).ToArray(), From = startedOn.ToDateTime(TimeOnly.MinValue) }, cancellationToken);
            var closesByInstrument = prices
                .GroupBy(x => x.InstrumentId)
                .ToDictionary(x => x.Key, x => (IReadOnlyList<(DateOnly Date, double Close)>)[.. x.Select(y => (y.Date, y.Close))]);
            var benchmarkCloses = benchmarkId is { } id ? closesByInstrument.GetValueOrDefault(id) ?? [] : [];
            var lastDecision = await sql.QuerySingleOrDefaultAsync<LastDecisionRow>(LastDecisionRow.Sql, new { PortfolioId = portfolio.Id }, cancellationToken);

            var curve = ModelPortfolioHistory.Curve(
                portfolio, closesByInstrument.Where(x => x.Key != benchmarkId).ToDictionary(x => x.Key, x => x.Value), benchmarkCloses);
            var positions = PositionsOf(portfolio, instruments.ToDictionary(x => x.Id), closesByInstrument);
            var cash = portfolio.Holdings().Cash;
            decimal? value = positions.All(x => x.Value is not null) ? cash + positions.Sum(x => x.Value!.Value) : null;
            var startingCapital = portfolio.Transactions.Sum(NetDepositOf);
            var nextDecisionDate = lastDecision is null ? today : DecisionCalendar.MonthlyAfter(lastDecision.FirstDecisionDate, lastDecision.DecisionDate);

            return new Response(
                nextDecisionDate,
                nextDecisionDate <= today,
                rules.TargetPositions,
                rules.RebalanceLowerBand,
                rules.RebalanceUpperBand,
                rules.CostBasisPoints,
                RunSystemPortfolio.RunSystemPortfolio.StartingCapital,
                StartDecisionDate: null,
                new Summary(
                    startedOn,
                    startingCapital,
                    cash,
                    value,
                    value is { } total && startingCapital > 0 ? (double)(total / startingCapital) - 1 : null,
                    curve is [var first, .., var last] ? last.Benchmark / first.Benchmark - 1 : null,
                    lastDecision?.DecisionDate,
                    lastDecision?.ExecutedOn),
                [.. positions.Select(x => x with { Weight = value is { } total && x.Value is { } positionValue ? (double)(positionValue / total) : null })],
                curve);
        }

        private static List<Position> PositionsOf(
            Portfolio portfolio,
            IReadOnlyDictionary<Guid, InstrumentRow> instruments,
            IReadOnlyDictionary<Guid, IReadOnlyList<(DateOnly Date, double Close)>> closesByInstrument)
        {
            var costBasis = portfolio.CostBasis();
            var openedOn = ModelPortfolioHistory.OpenedOn(portfolio);
            return
            [
                .. portfolio.Holdings().Positions.Select(x =>
                {
                    var latest = closesByInstrument.GetValueOrDefault(x.Key) is [.., var last] ? last : ((DateOnly Date, double Close)?)null;
                    decimal? close = latest is { } known ? (decimal)known.Close : null;
                    decimal? value = close is { } knownClose
                        ? Math.Round(x.Value * knownClose, Transaction.MoneyDecimals, MidpointRounding.AwayFromZero)
                        : null;
                    var cost = Math.Round(costBasis[x.Key], Transaction.MoneyDecimals, MidpointRounding.AwayFromZero);
                    var instrument = instruments[x.Key];
                    return new Position(instrument.Ticker, instrument.Name, x.Value, openedOn[x.Key], cost, latest?.Date, close, value, value - cost, Weight: null);
                }),
            ];
        }

        private static decimal NetDepositOf(Transaction transaction) => transaction.Kind switch
        {
            TransactionKind.Deposit => transaction.Amount,
            TransactionKind.Withdrawal => -transaction.Amount,
            _ => 0m,
        };
    }
}
