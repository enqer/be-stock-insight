using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Features.Portfolios.GetModelPortfolio;

namespace StockInsight.Features.Tests.Portfolios;

public sealed class ModelPortfolioHistoryTests
{
    private static readonly DateOnly _saturday = new(2025, 2, 15);
    private static readonly DateOnly _monday = new(2025, 2, 17);
    private static readonly DateOnly _wednesday = new(2025, 2, 19);
    private static readonly DateOnly _friday = new(2025, 2, 21);
    private static readonly Guid _first = Guid.CreateVersion7();
    private static readonly Guid _second = Guid.CreateVersion7();

    [Fact]
    public void Should_DateHoldingFromItsLatestOpening_When_PositionWasClosedAndBoughtAgain()
    {
        // Arrange
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_monday, 10_000m);
        portfolio.Buy(_monday, _first, 10m, 100m, 0m);
        portfolio.Buy(_monday, _second, 10m, 100m, 0m);
        portfolio.Sell(_wednesday, _first, 10m, 110m, 0m);
        portfolio.Buy(_friday, _first, 5m, 105m, 0m);

        // Act
        var openedOn = ModelPortfolioHistory.OpenedOn(portfolio);

        // Assert
        (openedOn[_first], openedOn[_second]).ShouldBe((_friday, _monday));
    }

    [Fact]
    public void Should_IndexPortfolioAndBenchmarkToHundredAtStart_When_ValuingEverySession()
    {
        // Arrange
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_monday, 1_000m);
        portfolio.Buy(_monday, _first, 10m, 50m, 0m);
        var closes = new Dictionary<Guid, IReadOnlyList<(DateOnly Date, double Close)>>
        {
            [_first] = [(_monday, 50), (_friday, 60)],
        };
        IReadOnlyList<(DateOnly Date, double Close)> benchmark = [(_monday, 2_000), (_wednesday, 2_100), (_friday, 2_200)];

        // Act
        var curve = ModelPortfolioHistory.Curve(portfolio, closes, benchmark);

        // Assert
        curve.Select(x => x.Date).ShouldBe([_monday, _wednesday, _friday]);
        curve.Select(x => x.Portfolio).ShouldBe([100, 100, 110], tolerance: 1e-9);
        curve.Select(x => x.Benchmark).ShouldBe([100, 105, 110], tolerance: 1e-9);
    }

    [Fact]
    public void Should_SkipSession_When_HeldCompanyHasNoCloseYet()
    {
        // Arrange
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_monday, 1_000m);
        portfolio.Buy(_monday, _first, 10m, 50m, 0m);
        var closes = new Dictionary<Guid, IReadOnlyList<(DateOnly Date, double Close)>>
        {
            [_first] = [(_wednesday, 50), (_friday, 55)],
        };
        IReadOnlyList<(DateOnly Date, double Close)> benchmark = [(_monday, 2_000), (_wednesday, 2_100), (_friday, 2_200)];

        // Act
        var curve = ModelPortfolioHistory.Curve(portfolio, closes, benchmark);

        // Assert
        curve.Select(x => x.Date).ShouldBe([_wednesday, _friday]);
        curve.Select(x => x.Portfolio).ShouldBe([100, 105], tolerance: 1e-9);
        curve.Select(x => x.Benchmark).ShouldBe([100, 2_200.0 / 2_100 * 100], tolerance: 1e-9);
    }

    [Fact]
    public void Should_CountCashFromFirstSession_When_DepositIsOnWeekendBeforeAnyTrade()
    {
        // Arrange
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_saturday, 1_000m);
        portfolio.Buy(_wednesday, _first, 10m, 50m, 0m);
        var closes = new Dictionary<Guid, IReadOnlyList<(DateOnly Date, double Close)>>
        {
            [_first] = [(_wednesday, 50), (_friday, 60)],
        };
        IReadOnlyList<(DateOnly Date, double Close)> benchmark = [(_monday, 2_000), (_wednesday, 2_100), (_friday, 2_200)];

        // Act
        var curve = ModelPortfolioHistory.Curve(portfolio, closes, benchmark);

        // Assert
        curve.Select(x => x.Date).ShouldBe([_monday, _wednesday, _friday]);
        curve.Select(x => x.Portfolio).ShouldBe([100, 100, 110], tolerance: 1e-9);
    }

    [Fact]
    public void Should_ValueOnlyIndexSessions_When_StockHasNewerCloseThanIndex()
    {
        // Arrange
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_monday, 1_000m);
        portfolio.Buy(_monday, _first, 10m, 50m, 0m);
        var closes = new Dictionary<Guid, IReadOnlyList<(DateOnly Date, double Close)>>
        {
            [_first] = [(_monday, 50), (_wednesday, 55), (_friday, 60)],
        };
        IReadOnlyList<(DateOnly Date, double Close)> benchmark = [(_monday, 2_000), (_wednesday, 2_100)];

        // Act
        var curve = ModelPortfolioHistory.Curve(portfolio, closes, benchmark);

        // Assert
        curve.Select(x => (x.Date, x.Portfolio, x.Benchmark)).ShouldBe([(_monday, 100, 100), (_wednesday, 105, 105)]);
    }
}
