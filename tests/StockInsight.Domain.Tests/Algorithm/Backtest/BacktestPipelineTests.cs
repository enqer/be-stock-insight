using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Algorithm.Backtest.Enums;
using StockInsight.Domain.Algorithm.Backtest.Models;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market.Models;
using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Backtest;

public sealed class BacktestPipelineTests
{
    private static readonly StrategyRules _twoPositions = StrategyRules.Production with { TargetPositions = 2 };
    private static readonly DateOnly _first = new(2020, 2, 15);
    private static readonly DateOnly _second = new(2020, 5, 15);

    private static AcceptedCompany Company(string ticker, double roic, double price, params DecisionPoint[] laterDecisions)
    {
        var prices = Enumerable.Range(0, 7)
            .Select(x => new DateOnly(2020, 1, 1).AddMonths(x).AddMonths(1).AddDays(-1))
            .Select(x => new PricePoint(x, price));
        DecisionPoint[] series =
        [
            TestDecision.Passing() with { PublicationDate = new DateOnly(2020, 1, 10), Returns = TestDecision.Passing().Returns with { Roic = roic } },
            .. laterDecisions,
        ];
        return new AcceptedCompany(ticker, series, new PriceSeries(prices));
    }

    private static AcceptedCompany[] Universe(params AcceptedCompany[] extra) =>
    [
        Company("AAA", 0.30, 10), Company("BBB", 0.25, 10), Company("CCC", 0.20, 10),
        Company("DDD", 0.15, 10), Company("EEE", 0.12, 10), .. extra,
    ];

    [Fact]
    public void Should_BuyTopOfRankingAtDelayedPrice_When_FirstDecisionIsMade()
    {
        // Arrange
        var universe = Universe();

        // Act
        var result = BacktestPipeline.Run(universe, [_first], _twoPositions);

        // Assert
        result.Trades.Select(x => (x.Side, x.Ticker)).ShouldBe([(TradeSide.Buy, "AAA"), (TradeSide.Buy, "BBB")]);
        result.Buys.ShouldBe(2);
        result.Curve[0].Value.ShouldBe(1.0);
        result.Curve[1].PositionCount.ShouldBe(2);
        result.Curve[1].Value.ShouldBe(1 / (1 + 39 / 1e4), 1e-12);
    }

    [Fact]
    public void Should_SellAndReplaceCompany_When_ItFailsGate()
    {
        // Arrange
        var failing = TestDecision.Passing() with { PublicationDate = new DateOnly(2020, 4, 10), Returns = TestDecision.Passing().Returns with { Roic = 0.01 } };
        var universe = Universe();
        universe[0] = Company("AAA", 0.30, 10, failing);

        // Act
        var result = BacktestPipeline.Run(universe, [_first, _second], _twoPositions);

        // Assert
        var sale = result.Trades.Single(x => x.Side == TradeSide.Sell);
        sale.Ticker.ShouldBe("AAA");
        result.Trades[^1].ShouldBe(new Trade(_second, TradeSide.Buy, "CCC", 10));
        result.Sells.ShouldBe(1);
    }

    [Fact]
    public void Should_NotBuyCompany_When_ItIsSuspendedWithStalePrice()
    {
        // Arrange
        var universe = Universe(Company("AAB", 0.20, 10) with { Prices = new PriceSeries([new PricePoint(_first.AddDays(-92), 10)]) });

        // Act
        var result = BacktestPipeline.Run(universe, [_first], _twoPositions);

        // Assert
        result.Trades.Select(x => x.Ticker).ShouldNotContain("AAB");
        result.Rankings[0].Ranking.Select(x => x.Ticker).ShouldNotContain("AAB");
    }

    [Fact]
    public void Should_HaveNoRankingAndNoEntry_When_FewerThanThreeCandidates()
    {
        // Arrange
        AcceptedCompany[] universe = [Company("AAA", 0.3, 10), Company("BBB", 0.2, 10)];

        // Act
        var result = BacktestPipeline.Run(universe, [_first], _twoPositions);

        // Assert
        result.Rankings.ShouldBeEmpty();
        result.Buys.ShouldBe(0);
    }
}
