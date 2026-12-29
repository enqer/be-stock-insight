using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Algorithm.Strategy;

namespace StockInsight.Domain.Tests.Algorithm.Strategy;

public sealed class PortfolioStrategyBookTests
{
    private static readonly DateOnly _date = new(2026, 11, 16);
    private static readonly Dictionary<string, Guid> _instruments = new()
    {
        ["LPP"] = Guid.CreateVersion7(),
        ["DNP"] = Guid.CreateVersion7(),
    };

    private static (Portfolio Portfolio, PortfolioStrategyBook Book) Funded(decimal cash)
    {
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_date, cash);
        return (portfolio, new PortfolioStrategyBook(portfolio, _instruments));
    }

    [Fact]
    public void Should_RoundQuantityDownAndNeverSpendMoreThanAmount_When_Buying()
    {
        // Arrange
        var (portfolio, book) = Funded(100_000m);

        // Act
        book.Buy(_date, "LPP", 8_333.33, 15_450);

        // Assert
        portfolio.Transactions.Last().ShouldSatisfyAllConditions(
            x => x.Quantity.ShouldBe(0.539374m),
            x => x.Amount.ShouldBe(8_333.33m),
            x => x.Fee.ShouldBe(0m));
        book.Cash.ShouldBe(91_666.67);
    }

    [Fact]
    public void Should_KeepHeldTickersInOrderInWhichPositionsWereOpened_When_PositionIsClosedAndReopened()
    {
        // Arrange
        var (_, book) = Funded(1_000m);

        // Act
        book.Buy(_date, "LPP", 100, 10);
        book.Buy(_date, "DNP", 100, 10);
        book.Sell(_date.AddDays(1), "LPP", 10);
        book.Buy(_date.AddDays(2), "LPP", 100, 10);

        // Assert
        book.HeldTickers.ShouldBe(["DNP", "LPP"]);
    }

    [Fact]
    public void Should_KeepPurchaseOrder_When_ManyPositionsAreOpenedOnOneDay()
    {
        // Arrange
        var tickersInPurchaseOrder = Enumerable.Range(0, 12).Select(i => $"T{i * 5 % 12:00}").ToList();
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
        portfolio.Deposit(_date, 12_000m);
        var book = new PortfolioStrategyBook(portfolio, tickersInPurchaseOrder.ToDictionary(x => x, _ => Guid.CreateVersion7()));

        // Act
        foreach (var ticker in tickersInPurchaseOrder)
        {
            book.Buy(_date, ticker, 1_000, 10);
        }

        // Assert
        book.HeldTickers.ShouldBe(tickersInPurchaseOrder);
    }

    [Fact]
    public void Should_MovePositionToTarget_When_Trimming()
    {
        // Arrange
        var (_, book) = Funded(1_000m);
        book.Buy(_date, "LPP", 100, 100);

        // Act
        book.TrimTo(_date, "LPP", 60, 100);

        // Assert
        book.Units("LPP").ShouldBe(0.6);
    }

    [Fact]
    public void Should_MovePositionToTarget_When_ToppingUp()
    {
        // Arrange
        var (_, book) = Funded(1_000m);
        book.Buy(_date, "LPP", 100, 100);
        book.TrimTo(_date, "LPP", 60, 100);

        // Act
        book.TopUpTo(_date, "LPP", 80, 100);

        // Assert
        book.Units("LPP").ShouldBe(0.8);
    }

    [Fact]
    public void Should_ClosePosition_When_Selling()
    {
        // Arrange
        var (_, book) = Funded(1_000m);
        book.Buy(_date, "LPP", 100, 100);
        book.TrimTo(_date, "LPP", 60, 100);
        book.TopUpTo(_date, "LPP", 80, 100);

        // Act
        book.Sell(_date, "LPP", 100);

        // Assert
        book.Holds("LPP").ShouldBeFalse();
        book.Cash.ShouldBe(1_000);
    }

    [Fact]
    public void Should_SkipTrade_When_ItIsWorthLessThanGrosz()
    {
        // Arrange
        var (portfolio, book) = Funded(1_000m);

        // Act
        book.Buy(_date, "LPP", 0.001, 0.123);

        // Assert
        portfolio.Transactions.ShouldHaveSingleItem();
        book.PositionCount.ShouldBe(0);
    }
}
