using StockInsight.Domain.Algorithm.Backtest.Performance.Models;
using StockInsight.Features.Backtest.SimulatePortfolio;

namespace StockInsight.Features.Tests.Backtest;

public sealed class SimulatePortfolioCurveTests
{
    [Fact]
    public void Should_TakePortfolioAfterTradingOnEveryBenchmarkDate_When_PortfolioCurveStartsBeforeFirstTrade()
    {
        // Arrange
        var first = new DateOnly(2019, 3, 4);
        var second = new DateOnly(2019, 4, 4);
        CurvePoint[] portfolio = [new(first, 1.0, 0), new(first, 0.99, 12), new(second, 1.05, 12)];
        CurvePoint[] benchmark = [new(first, 1.0, 300), new(second, 1.02, 300)];

        // Act
        var curve = SimulatePortfolio.Handler.CurveOf(portfolio, benchmark);

        // Assert
        curve.ShouldBe([new SimulatePortfolio.ValuePoint(first, 0.99, 1.0, 12), new SimulatePortfolio.ValuePoint(second, 1.05, 1.02, 12)]);
    }
}
