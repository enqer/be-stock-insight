using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Enums;
using StockInsight.Features.Portfolios.GetModelPortfolioDecisions.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Portfolios.GetModelPortfolioDecisions;

public static partial class GetModelPortfolioDecisions
{
    internal sealed class Handler(AppDbContext dbContext, ISqlRepository sql) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var portfolio = await dbContext.Portfolios
                .AsNoTracking()
                .Include(x => x.Transactions)
                .SingleOrDefaultAsync(x => x.OwnerId == User.SystemId && x.DeletedAt == null, cancellationToken);
            if (portfolio is null)
            {
                return [];
            }

            var parameters = new { PortfolioId = portfolio.Id };
            var runs = await sql.QueryAsync<DecisionRunRow>(DecisionRunRow.Sql, parameters, cancellationToken);
            var rankingByRun = (await sql.QueryAsync<RankingRow>(RankingRow.Sql, parameters, cancellationToken)).ToLookup(x => x.DecisionRunId);
            var verdictsByRun = (await sql.QueryAsync<VerdictRow>(VerdictRow.Sql, parameters, cancellationToken)).ToLookup(x => x.DecisionRunId);
            var trades = portfolio.Transactions.Where(x => x.Kind is TransactionKind.Buy or TransactionKind.Sell).ToList();
            var costOfSharesSold = portfolio.CostOfSharesSold();
            var instruments = (await sql.QueryAsync<InstrumentRow>(
                    InstrumentRow.Sql, new { InstrumentIds = trades.Select(x => x.InstrumentId!.Value).Distinct().ToArray() }, cancellationToken))
                .ToDictionary(x => x.Id);

            return
            [
                .. runs.Select(x => ResponseOf(
                    x, portfolio, [.. rankingByRun[x.Id]], [.. verdictsByRun[x.Id]], [.. trades.Where(y => y.Date == x.ExecutedOn)], instruments, costOfSharesSold)),
            ];
        }

        private static Response ResponseOf(
            DecisionRunRow run,
            Portfolio portfolio,
            IReadOnlyList<RankingRow> ranking,
            IReadOnlyList<VerdictRow> verdicts,
            IReadOnlyList<Transaction> trades,
            IReadOnlyDictionary<Guid, InstrumentRow> instruments,
            IReadOnlyDictionary<Guid, decimal> costOfSharesSold)
        {
            var reasonByInstrument = verdicts.ToDictionary(x => x.InstrumentId, x => Enum.Parse<GateReason>(x.Reason));
            var rankByInstrument = ranking.ToDictionary(x => x.InstrumentId, x => x.Position);
            var heldBefore = portfolio.HoldingsOn(run.ExecutedOn.AddDays(-1)).Positions;
            var heldAfter = portfolio.HoldingsOn(run.ExecutedOn).Positions;

            return new Response(
                run.DecisionDate,
                run.ExecutedOn,
                [.. reasonByInstrument.Values.GroupBy(x => x).OrderBy(x => x.Key).Select(x => new ReasonCount(x.Key, x.Count()))],
                [
                    .. ranking.Select(x => new RankedCompany(
                        x.Position, x.Ticker, x.Name, x.Score, x.HeadroomPercentile, x.RoiicPercentile, x.CashConversionPercentile)),
                ],
                ranking.Count > 0 ? null : NoRankingReasonOf(heldAfter.Count),
                [
                    .. trades
                        .Select(x =>
                        {
                            var instrumentId = x.InstrumentId!.Value;
                            var instrument = instruments[instrumentId];
                            var soldCost = costOfSharesSold.TryGetValue(x.Id, out var cost) ? cost : (decimal?)null;
                            var proceeds = x.Amount - x.Fee;
                            return new Trade(
                                instrument.Ticker,
                                instrument.Name,
                                x.Kind,
                                PurposeOf(x.Kind, heldBefore.ContainsKey(instrumentId), heldAfter.ContainsKey(instrumentId)),
                                x.Quantity!.Value,
                                x.Price!.Value,
                                x.Amount,
                                reasonByInstrument.TryGetValue(instrumentId, out var reason) ? reason : null,
                                rankByInstrument.TryGetValue(instrumentId, out var rank) ? rank : null,
                                soldCost is { } knownCost ? Math.Round(proceeds - knownCost, Transaction.MoneyDecimals, MidpointRounding.AwayFromZero) : null,
                                soldCost is > 0 ? (double)(proceeds / soldCost.Value) - 1 : null);
                        })
                        .OrderBy(x => x.Purpose)
                        .ThenBy(x => x.Ticker, StringComparer.Ordinal),
                ]);
        }

        private static NoRankingReason NoRankingReasonOf(int positionsHeld) =>
            positionsHeld >= StrategyRules.Production.TargetPositions ? NoRankingReason.PortfolioFull : NoRankingReason.TooFewCandidates;

        private static TradePurpose PurposeOf(TransactionKind kind, bool heldBefore, bool heldAfter) => kind switch
        {
            TransactionKind.Buy => heldBefore ? TradePurpose.TopUp : TradePurpose.Entry,
            _ => heldAfter ? TradePurpose.Trim : TradePurpose.Exit,
        };
    }
}
