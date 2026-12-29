using StockInsight.Domain.Algorithm.Backtest.Enums;
using StockInsight.Domain.Algorithm.Backtest.Models;
using StockInsight.Domain.Algorithm.Decisions.Gate.Enums;
using StockInsight.Domain.Algorithm.Strategy.Ranking.Models;
using StockInsight.Features.Backtest.SimulatePortfolio;

namespace StockInsight.Features.Tests.Backtest;

public sealed class SimulatePortfolioStartEntryTests
{
    [Fact]
    public void Should_KeepEveryRankingMeasureInItsOwnField_When_MappingStartDecision()
    {
        // Arrange
        var start = new DateOnly(2019, 3, 4);
        var decision = new SimulatePortfolio.StartDecision(
            start,
            [new SimulatePortfolio.ReasonCount(GateReason.Passed, 1)],
            [new RankedCandidate("LPP", 0.9, 0.8, 0.7, 0.6)],
            [new Trade(start, TradeSide.Buy, "LPP", 12_000)]);
        var nameByTicker = new Dictionary<string, string> { ["LPP"] = "LPP SA" };

        // Act
        var entry = SimulatePortfolio.Handler.StartEntryOf(decision, nameByTicker);

        // Assert
        entry.Ranking.ShouldBe([new SimulatePortfolio.RankingEntry("LPP", "LPP SA", 0.9, 0.8, 0.7, 0.6)]);
        entry.Purchases.ShouldBe([new SimulatePortfolio.TradeEntry(start, TradeSide.Buy, "LPP", "LPP SA", 12_000)]);
    }
}
