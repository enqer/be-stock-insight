using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;

namespace StockInsight.Domain.Tests.Aggregates;

public sealed class PortfolioTests
{
    private static readonly DateOnly _monday = new(2026, 11, 9);
    private static readonly DateOnly _tuesday = new(2026, 11, 10);
    private static readonly DateOnly _wednesday = new(2026, 11, 11);
    private static readonly Guid _lpp = Guid.CreateVersion7();

    private static Portfolio Funded(decimal cash, DateOnly? on = null)
    {
        var portfolio = Portfolio.Create("Portfel modelowy", PortfolioKind.System);
        portfolio.Deposit(on ?? _monday, cash);
        return portfolio;
    }

    [Fact]
    public void Should_UpdateCashAndPositionsIncludingFees_When_BuyingAndSelling()
    {
        // Arrange
        var portfolio = Funded(100_000m);

        // Act
        portfolio.Buy(_monday, _lpp, 2m, 15_000m, 117m);
        portfolio.Buy(_tuesday, _lpp, 1m, 16_000m, 62.4m);
        portfolio.Sell(_tuesday, _lpp, 1m, 17_000m, 66.3m);
        var holdings = portfolio.Holdings();

        // Assert
        holdings.Cash.ShouldBe(100_000m - 30_117m - 16_062.4m + 17_000m - 66.3m);
        holdings.Positions.ShouldBe(new Dictionary<Guid, decimal> { [_lpp] = 2m });
        portfolio.Transactions.Count.ShouldBe(4);
    }

    [Fact]
    public void Should_ReduceCash_When_Withdrawing()
    {
        // Arrange
        var portfolio = Funded(1_000m);

        // Act
        portfolio.Withdraw(_tuesday, 400m);

        // Assert
        portfolio.Holdings().Cash.ShouldBe(600m);
    }

    [Fact]
    public void Should_RemovePosition_When_WholePositionIsSold()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 0.1m, 400m, 0m);
        portfolio.Buy(_monday, _lpp, 0.2m, 400m, 0m);
        var wholePosition = portfolio.Holdings().Positions[_lpp];

        // Act
        portfolio.Sell(_monday, _lpp, wholePosition, 400m, 0m);

        // Assert
        portfolio.Holdings().Positions.ShouldBeEmpty();
    }

    [Fact]
    public void Should_RejectBackdatedTransaction_When_WholeHistoryWouldNotStayValid()
    {
        // Arrange
        var portfolio = Funded(1_000m, _tuesday);
        portfolio.Buy(_wednesday, _lpp, 1m, 900m, 0m);

        // Act
        var backdatedBuy = () => portfolio.Buy(_monday, _lpp, 1m, 100m, 0m);
        var backdatedWithdrawal = () => portfolio.Withdraw(_tuesday, 200m);

        // Assert
        Should.Throw<InvalidOperationException>(backdatedBuy);
        Should.Throw<InvalidOperationException>(backdatedWithdrawal);
    }

    [Fact]
    public void Should_AcceptBackdatedTransaction_When_WholeHistoryStaysValid()
    {
        // Arrange
        var portfolio = Funded(1_000m, _tuesday);
        portfolio.Buy(_wednesday, _lpp, 1m, 900m, 0m);

        // Act
        portfolio.Deposit(_monday, 500m);
        portfolio.Buy(_monday, _lpp, 1m, 100m, 0m);

        // Assert
        portfolio.Holdings().ShouldSatisfyAllConditions(
            x => x.Cash.ShouldBe(500m),
            x => x.Positions[_lpp].ShouldBe(2m));
    }

    [Fact]
    public void Should_RejectDeletion_When_LaterHistoryDependsOnTransaction()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_tuesday, _lpp, 1m, 500m, 0m);
        portfolio.Buy(_tuesday, _lpp, 1m, 300m, 0m);
        var deposit = portfolio.Transactions.First();

        // Act
        var act = () => portfolio.DeleteTransaction(deposit.Id);

        // Assert
        Should.Throw<InvalidOperationException>(act);
    }

    [Fact]
    public void Should_RejectDeletion_When_TransactionBelongsToAnotherPortfolio()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_tuesday, _lpp, 1m, 500m, 0m);
        var otherPortfoliosTransaction = Funded(1m, _monday).Transactions.Single();
        portfolio.Buy(_tuesday, _lpp, 1m, 300m, 0m);

        // Act
        var act = () => portfolio.DeleteTransaction(otherPortfoliosTransaction.Id);

        // Assert
        Should.Throw<InvalidOperationException>(act);
    }

    [Fact]
    public void Should_StopCountingTransaction_When_ItIsDeleted()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_tuesday, _lpp, 1m, 500m, 0m);
        portfolio.Buy(_tuesday, _lpp, 1m, 300m, 0m);
        var wrongBuy = portfolio.Transactions.Last();

        // Act
        portfolio.DeleteTransaction(wrongBuy.Id);

        // Assert
        portfolio.Holdings().ShouldSatisfyAllConditions(
            x => x.Cash.ShouldBe(500m),
            x => x.Positions[_lpp].ShouldBe(1m));
        portfolio.Transactions.Count.ShouldBe(2);
    }

    [Fact]
    public void Should_RejectDeletion_When_TransactionIsAlreadyDeleted()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_tuesday, _lpp, 1m, 500m, 0m);
        portfolio.Buy(_tuesday, _lpp, 1m, 300m, 0m);
        var wrongBuy = portfolio.Transactions.Last();
        portfolio.DeleteTransaction(wrongBuy.Id);

        // Act
        var act = () => portfolio.DeleteTransaction(wrongBuy.Id);

        // Assert
        Should.Throw<InvalidOperationException>(act);
    }

    [Fact]
    public void Should_RoundTradeAmountToGroszHalfAwayFromZero_When_Buying()
    {
        // Arrange
        var portfolio = Funded(100_000m);

        // Act
        portfolio.Buy(_monday, _lpp, 7m, 0.123m, 0m);
        portfolio.Buy(_monday, _lpp, 3m, 0.335m, 0m);
        portfolio.Buy(_monday, Guid.CreateVersion7(), 0.412324m, 15_450m, 0m);

        // Assert
        portfolio.Transactions.Skip(1).Select(x => x.Amount).ShouldBe([0.86m, 1.01m, 6_370.41m]);
    }

    [Fact]
    public void Should_KeepQuantityExact_When_TradeAmountIsRounded()
    {
        // Arrange
        var portfolio = Funded(100_000m);
        portfolio.Buy(_monday, _lpp, 7m, 0.123m, 0m);
        portfolio.Buy(_monday, _lpp, 3m, 0.335m, 0m);
        portfolio.Buy(_monday, Guid.CreateVersion7(), 0.412324m, 15_450m, 0m);
        var wholePosition = portfolio.Holdings().Positions[_lpp];

        // Act
        portfolio.Sell(_monday, _lpp, wholePosition, 0.2m, 0m);

        // Assert
        portfolio.Holdings().Positions.Keys.ShouldNotContain(_lpp);
    }

    [Fact]
    public void Should_RejectInvalidValuesAndChangeNothing()
    {
        // Arrange
        var portfolio = Funded(1_000m);

        // Act
        var sellingUnheldPosition = () => portfolio.Sell(_monday, _lpp, 1m, 500m, 0m);
        var buyingZeroQuantity = () => portfolio.Buy(_monday, _lpp, 0m, 1m, 0m);
        var buyingWithNegativeFee = () => portfolio.Buy(_monday, _lpp, 1m, 1m, -1m);
        var depositingNegativeAmount = () => portfolio.Deposit(_monday, -5m);
        var depositingFractionOfGrosz = () => portfolio.Deposit(_monday, 10.005m);
        var buyingQuantityWithTooManyDecimalPlaces = () => portfolio.Buy(_monday, _lpp, 0.1234567m, 1m, 0m);
        var buyingWithFeeFractionOfGrosz = () => portfolio.Buy(_monday, _lpp, 1m, 1m, 0.001m);
        var buyingTradeWorthLessThanGrosz = () => portfolio.Buy(_monday, _lpp, 0.01m, 0.123m, 0m);

        // Assert
        Should.Throw<InvalidOperationException>(sellingUnheldPosition);
        Should.Throw<ArgumentOutOfRangeException>(buyingZeroQuantity);
        Should.Throw<ArgumentOutOfRangeException>(buyingWithNegativeFee);
        Should.Throw<ArgumentOutOfRangeException>(depositingNegativeAmount);
        Should.Throw<ArgumentOutOfRangeException>(depositingFractionOfGrosz);
        Should.Throw<ArgumentOutOfRangeException>(buyingQuantityWithTooManyDecimalPlaces);
        Should.Throw<ArgumentOutOfRangeException>(buyingWithFeeFractionOfGrosz);
        Should.Throw<ArgumentOutOfRangeException>(buyingTradeWorthLessThanGrosz);
        portfolio.Holdings().Cash.ShouldBe(1_000m);
        portfolio.Transactions.Count.ShouldBe(1);
    }
}
