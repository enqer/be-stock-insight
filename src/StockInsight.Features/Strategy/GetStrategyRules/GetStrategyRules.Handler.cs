using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Features.Common.Handlers;

namespace StockInsight.Features.Strategy.GetStrategyRules;

public static partial class GetStrategyRules
{
    internal sealed class Handler : IHandler
    {
        public Response Handle()
        {
            var rules = StrategyRules.Production;
            return new Response(
                rules.TargetPositions,
                rules.RebalanceLowerBand,
                rules.RebalanceUpperBand,
                rules.MaxEntryPriceAgeDays,
                rules.MinCandidates,
                BacktestBook.CostBasisPoints);
        }
    }
}
