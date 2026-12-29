using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Strategy;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Portfolios.Common;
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
                    SystemPortfolio.StartingCapital,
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
            var latestCloses = closesByInstrument
                .Where(x => x.Value.Count > 0)
                .ToDictionary(x => x.Key, x => (decimal)x.Value[^1].Close);
            var valuation = portfolio.ValueAt(latestCloses);
            var value = valuation.Value;
            var netDeposits = valuation.NetDeposits;
            var instrumentsById = instruments.ToDictionary(x => x.Id);
            var openedOn = ModelPortfolioHistory.OpenedOn(portfolio);
            var nextDecisionDate = lastDecision is null ? today : DecisionCalendar.MonthlyAfter(lastDecision.FirstDecisionDate, lastDecision.DecisionDate);

            return new Response(
                nextDecisionDate,
                nextDecisionDate <= today,
                SystemPortfolio.StartingCapital,
                StartDecisionDate: null,
                new Summary(
                    startedOn,
                    netDeposits,
                    valuation.Cash,
                    value,
                    value is { } total && netDeposits > 0 ? (double)(total / netDeposits) - 1 : null,
                    curve is [var first, .., var last] ? last.Benchmark / first.Benchmark - 1 : null,
                    lastDecision?.DecisionDate),
                [
                    .. valuation.Positions.Select(x => new Position(
                        instrumentsById[x.InstrumentId].Ticker,
                        instrumentsById[x.InstrumentId].Name,
                        openedOn[x.InstrumentId],
                        x.Cost,
                        x.Value,
                        x.Profit,
                        value is { } total && x.Value is { } positionValue ? (double)(positionValue / total) : null)),
                ],
                curve);
        }
    }
}
