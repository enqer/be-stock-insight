using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Aggregates.Users;

namespace StockInsight.Domain.Tests.Aggregates;

public sealed class PortfolioTests
{
    private static readonly DateOnly _monday = new(2026, 11, 9);
    private static readonly DateOnly _tuesday = new(2026, 11, 10);
    private static readonly DateOnly _wednesday = new(2026, 11, 11);
    private static readonly Guid _lpp = Guid.CreateVersion7();

    private static Portfolio Funded(decimal cash, DateOnly? on = null)
    {
        var portfolio = Portfolio.Create("Portfel modelowy", User.SystemId);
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
    public void Should_KeepAverageCostIncludingBuyFees_When_SellingPartOfPosition()
    {
        // Arrange
        var portfolio = Funded(100_000m);
        portfolio.Buy(_monday, _lpp, 2m, 15_000m, 117m);
        portfolio.Buy(_tuesday, _lpp, 1m, 16_000m, 62.4m);

        // Act
        portfolio.Sell(_wednesday, _lpp, 1m, 17_000m, 66.3m);

        // Assert
        portfolio.CostBasis()[_lpp].ShouldBe((30_117m + 16_062.4m) * 2 / 3);
    }

    [Fact]
    public void Should_HaveNoCostBasis_When_WholePositionIsSold()
    {
        // Arrange
        var portfolio = Funded(100_000m);
        portfolio.Buy(_monday, _lpp, 2m, 15_000m, 117m);

        // Act
        portfolio.Sell(_tuesday, _lpp, 2m, 16_000m, 62.4m);

        // Assert
        portfolio.CostBasis().ShouldBeEmpty();
    }

    [Fact]
    public void Should_ChargeEachSaleItsShareOfAverageCost_When_PositionIsSoldInParts()
    {
        // Arrange
        var portfolio = Funded(100_000m);
        portfolio.Buy(_monday, _lpp, 2m, 15_000m, 117m);
        portfolio.Buy(_tuesday, _lpp, 1m, 16_000m, 62.4m);
        portfolio.Sell(_wednesday, _lpp, 1m, 17_000m, 66.3m);
        portfolio.Sell(_wednesday, _lpp, 2m, 18_000m, 120m);
        var sales = portfolio.Transactions.Where(x => x.Kind == TransactionKind.Sell).ToDictionary(x => x.Quantity!.Value, x => x.Id);

        // Act
        var costOfSharesSold = portfolio.CostOfSharesSold();

        // Assert
        costOfSharesSold[sales[1m]].ShouldBe((30_117m + 16_062.4m) / 3);
        costOfSharesSold[sales[2m]].ShouldBe((30_117m + 16_062.4m) * 2 / 3);
    }

    [Fact]
    public void Should_CountSameDayBuysBeforeSells_When_SaleIsRecordedFirst()
    {
        // Arrange
        var portfolio = Funded(100_000m);
        portfolio.Buy(_monday, _lpp, 1m, 100m, 0m);

        // Act
        portfolio.Sell(_tuesday, _lpp, 1m, 150m, 0m);
        portfolio.Buy(_tuesday, _lpp, 1m, 200m, 0m);

        // Assert
        portfolio.CostBasis()[_lpp].ShouldBe(150m);
    }

    [Fact]
    public void Should_CountCashActuallyPaid_When_TradeAmountIsRoundedToGrosz()
    {
        // Arrange
        var portfolio = Funded(100m);

        // Act
        portfolio.Buy(_monday, _lpp, 1m, 0.335m, 0m);
        portfolio.Buy(_monday, _lpp, 1m, 0.335m, 0m);
        portfolio.Buy(_monday, _lpp, 1m, 0.335m, 0m);

        // Assert
        portfolio.Holdings().Cash.ShouldBe(98.98m);
        portfolio.CostBasis()[_lpp].ShouldBe(1.02m);
    }

    [Fact]
    public void Should_CountOnlyTransactionsUpToTheDay_When_AskedForHoldingsOnADay()
    {
        // Arrange
        var portfolio = Funded(10_000m);
        portfolio.Buy(_monday, _lpp, 2m, 1_000m, 0m);
        portfolio.Sell(_wednesday, _lpp, 2m, 1_100m, 0m);

        // Act
        var onTuesday = portfolio.HoldingsOn(_tuesday);

        // Assert
        (onTuesday.Cash, onTuesday.Positions[_lpp]).ShouldBe((8_000m, 2m));
        portfolio.Holdings().Positions.ShouldBeEmpty();
    }

    [Fact]
    public void Should_MultiplyQuantityAndKeepCost_When_SharesAreSplit()
    {
        // Arrange
        var portfolio = Funded(10_000m);
        portfolio.Buy(_monday, _lpp, 10m, 342m, 0m);

        // Act
        portfolio.SplitShares(_tuesday, _lpp, 1, 10);

        // Assert
        portfolio.Holdings().Positions[_lpp].ShouldBe(100m);
        portfolio.Holdings().Cash.ShouldBe(6_580m);
        portfolio.CostBasis()[_lpp].ShouldBe(3_420m);
    }

    [Fact]
    public void Should_SplitBeforeSameDayTrades_When_SameDayBuyIsRecordedFirst()
    {
        // Arrange
        var portfolio = Funded(10_000m);
        portfolio.Buy(_monday, _lpp, 10m, 342m, 0m);

        // Act
        portfolio.Buy(_tuesday, _lpp, 20m, 35m, 0m);
        portfolio.SplitShares(_tuesday, _lpp, 1, 10);
        portfolio.Sell(_tuesday, _lpp, 60m, 36m, 0m);

        // Assert
        portfolio.Holdings().Positions[_lpp].ShouldBe(60m);
        portfolio.CostBasis()[_lpp].ShouldBe(2_060m);
    }

    [Fact]
    public void Should_RoundSharesDownToLedgerPrecision_When_ConsolidationLeavesFraction()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 20m, 10m, 0m);

        // Act
        portfolio.SplitShares(_tuesday, _lpp, 3, 1);

        // Assert
        portfolio.Holdings().Positions[_lpp].ShouldBe(6.666666m);
        portfolio.CostBasis()[_lpp].ShouldBe(200m);
    }

    [Fact]
    public void Should_AddToCashWithoutChangingPositionOrCost_When_DividendIsReceived()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 10m, 50m, 0m);

        // Act
        portfolio.ReceiveDividend(_tuesday, _lpp, 30m);

        // Assert
        portfolio.Holdings().Cash.ShouldBe(530m);
        portfolio.Holdings().Positions[_lpp].ShouldBe(10m);
        portfolio.CostBasis()[_lpp].ShouldBe(500m);
    }

    [Fact]
    public void Should_AcceptDividend_When_PositionWasSoldBeforePayment()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 10m, 50m, 0m);
        portfolio.Sell(_tuesday, _lpp, 10m, 60m, 0m);

        // Act
        portfolio.ReceiveDividend(_wednesday, _lpp, 30m);

        // Assert
        portfolio.Holdings().Cash.ShouldBe(1_130m);
        portfolio.Holdings().Positions.ShouldBeEmpty();
    }

    [Fact]
    public void Should_CountOnlyDepositsLessWithdrawals_When_SummingNetDeposits()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 10m, 50m, 2m);
        portfolio.ReceiveDividend(_tuesday, _lpp, 30m);
        portfolio.Sell(_tuesday, _lpp, 4m, 60m, 1m);
        portfolio.SplitShares(_wednesday, _lpp, oldShares: 1, newShares: 2);
        portfolio.Deposit(_wednesday, 250m);
        portfolio.Withdraw(_wednesday, 400m);

        // Act
        var netDeposits = portfolio.NetDeposits();

        // Assert
        netDeposits.ShouldBe(850m);
    }

    [Fact]
    public void Should_NumberTransactionsInOrderOfRecording_When_ManyAreRecordedAtOnce()
    {
        // Arrange
        var portfolio = Funded(1_000m);

        // Act
        portfolio.Buy(_monday, _lpp, 1m, 10m, 0m);
        portfolio.Deposit(_monday, 5m);
        portfolio.Withdraw(_monday, 5m);

        // Assert
        portfolio.Transactions.Select(x => (x.Kind, x.Sequence)).ShouldBe(
            [(TransactionKind.Deposit, 1), (TransactionKind.Buy, 2), (TransactionKind.Deposit, 3), (TransactionKind.Withdrawal, 4)]);
    }

    [Fact]
    public void Should_RecordOnce_When_SameRequestIsRepeated()
    {
        // Arrange
        var requestId = Guid.NewGuid();
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 10m, 50m, 0m);
        portfolio.Sell(_tuesday, _lpp, 10m, 60m, 0m, requestId);

        // Act
        portfolio.Sell(_tuesday, _lpp, 10m, 60m, 0m, requestId);
        portfolio.Deposit(_wednesday, 100m, requestId);

        // Assert
        portfolio.Transactions.Count.ShouldBe(3);
        portfolio.Holdings().Cash.ShouldBe(1_100m);
    }

    [Fact]
    public void Should_ValuePositionsAtCloseRoundedToGrosz_When_EveryHeldStockHasClose()
    {
        // Arrange
        var dnp = Guid.CreateVersion7();
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 3m, 10m, 1m);
        portfolio.Buy(_monday, dnp, 1m, 50m, 0m);

        // Act
        var valuation = portfolio.ValueAt(new Dictionary<Guid, decimal> { [_lpp] = 10.335m, [dnp] = 55m });

        // Assert
        valuation.Positions.Select(x => (x.InstrumentId, x.Cost, x.Value, x.Profit)).ShouldBe(
            [(_lpp, 31m, (decimal?)31.01m, (decimal?)0.01m), (dnp, 50m, (decimal?)55m, (decimal?)5m)]);
        (valuation.Cash, valuation.Value, valuation.Profit).ShouldBe((919m, (decimal?)1_005.01m, (decimal?)5.01m));
    }

    [Fact]
    public void Should_HaveNoTotalValue_When_HeldStockHasNoClose()
    {
        // Arrange
        var portfolio = Funded(1_000m);
        portfolio.Buy(_monday, _lpp, 3m, 10m, 0m);

        // Act
        var valuation = portfolio.ValueAt(new Dictionary<Guid, decimal>());

        // Assert
        valuation.Positions.ShouldHaveSingleItem().Value.ShouldBeNull();
        (valuation.Value, valuation.Profit).ShouldBe(((decimal?)null, (decimal?)null));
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
    public void Should_AcceptDeletion_When_LaterDepositOnSameDayStillCoversPurchase()
    {
        // Arrange
        var portfolio = Funded(100m);
        portfolio.Buy(_monday, _lpp, 1m, 100m, 0m);
        portfolio.Deposit(_monday, 100m);
        var firstDeposit = portfolio.Transactions.First();

        // Act
        portfolio.DeleteTransaction(firstDeposit.Id);

        // Assert
        portfolio.Holdings().Cash.ShouldBe(0m);
    }

    [Fact]
    public void Should_RejectDeletion_When_LaterSplitNeedsTheBoughtShares()
    {
        // Arrange
        var portfolio = Funded(10_000m);
        portfolio.Buy(_monday, _lpp, 10m, 342m, 0m);
        var buy = portfolio.Transactions.Last();
        portfolio.SplitShares(_tuesday, _lpp, 1, 10);

        // Act
        var act = () => portfolio.DeleteTransaction(buy.Id);

        // Assert
        Should.Throw<InvalidOperationException>(act);
        portfolio.Holdings().Positions[_lpp].ShouldBe(100m);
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
    public void Should_RejectAndChangeNothing_When_TransactionValuesAreInvalid()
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
        var splittingUnheldPosition = () => portfolio.SplitShares(_monday, _lpp, 1, 10);
        var splittingWithoutChange = () => portfolio.SplitShares(_monday, _lpp, 2, 2);
        var splittingIntoZeroShares = () => portfolio.SplitShares(_monday, _lpp, 1, 0);
        var receivingNegativeDividend = () => portfolio.ReceiveDividend(_monday, _lpp, -1m);

        // Assert
        Should.Throw<InvalidOperationException>(sellingUnheldPosition);
        Should.Throw<ArgumentOutOfRangeException>(buyingZeroQuantity);
        Should.Throw<ArgumentOutOfRangeException>(buyingWithNegativeFee);
        Should.Throw<ArgumentOutOfRangeException>(depositingNegativeAmount);
        Should.Throw<ArgumentOutOfRangeException>(depositingFractionOfGrosz);
        Should.Throw<ArgumentOutOfRangeException>(buyingQuantityWithTooManyDecimalPlaces);
        Should.Throw<ArgumentOutOfRangeException>(buyingWithFeeFractionOfGrosz);
        Should.Throw<ArgumentOutOfRangeException>(buyingTradeWorthLessThanGrosz);
        Should.Throw<InvalidOperationException>(splittingUnheldPosition);
        Should.Throw<ArgumentException>(splittingWithoutChange);
        Should.Throw<ArgumentOutOfRangeException>(splittingIntoZeroShares);
        Should.Throw<ArgumentOutOfRangeException>(receivingNegativeDividend);
        portfolio.Holdings().Cash.ShouldBe(1_000m);
        portfolio.Transactions.Count.ShouldBe(1);
    }
}
