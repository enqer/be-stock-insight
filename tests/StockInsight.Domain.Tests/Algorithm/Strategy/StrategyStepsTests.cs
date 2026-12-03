using StockInsight.Domain.Algorithm.Backtest;
using StockInsight.Domain.Algorithm.Backtest.Enums;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market.Models;
using StockInsight.Domain.Algorithm.Strategy;
using StockInsight.Domain.Algorithm.Strategy.Models;
using StockInsight.Domain.Algorithm.Strategy.Ranking.Models;
using StockInsight.Domain.Algorithm.Strategy.Steps;

namespace StockInsight.Domain.Tests.Algorithm.Strategy;

public sealed class StrategyStepsTests
{
    private static readonly DateOnly _date = new(2020, 2, 15);
    private const int MaxEntryPriceAgeDays = 90;
    private const double CostRate = 0.0039;
    private static readonly StrategyRules _twoPositions = StrategyRules.Production with { TargetPositions = 2 };

    private static DatePricing Pricing(params (string Ticker, double Close)[] closes)
    {
        var prices = closes.ToDictionary(x => x.Ticker, x => new PriceSeries([new PricePoint(_date, x.Close)]), StringComparer.Ordinal);
        return new DatePricing(_date, prices);
    }

    private static RankedCandidate Ranked(string ticker) => new(ticker, 0.5, 0.5, 0.5, 0.5);

    [Fact]
    public void Should_TakeFirstPriceFromDateAndFallBackToLastKnown_When_Trading()
    {
        // Arrange
        var prices = new Dictionary<string, PriceSeries>(StringComparer.Ordinal)
        {
            ["A"] = new([new PricePoint(_date.AddDays(-3), 9), new PricePoint(_date.AddDays(2), 11)]),
            ["B"] = new([new PricePoint(_date.AddDays(-3), 7)]),
        };
        var pricing = new DatePricing(_date, prices);

        // Act
        var priceFromDate = pricing.TradePrice("A");
        var lastKnownPrice = pricing.TradePrice("B");

        // Assert
        priceFromDate.ShouldBe(11);
        lastKnownPrice.ShouldBe(7);
    }

    [Fact]
    public void Should_UseLastCloseOnOrBeforeDate_When_Valuing()
    {
        // Arrange
        var prices = new Dictionary<string, PriceSeries>(StringComparer.Ordinal)
        {
            ["A"] = new([new PricePoint(_date.AddDays(-3), 9), new PricePoint(_date.AddDays(2), 11)]),
        };
        var pricing = new DatePricing(_date, prices);

        // Act
        var valuationPrice = pricing.ValuationPrice("A");

        // Assert
        valuationPrice.ShouldBe(9);
    }

    [Fact]
    public void Should_AcceptEntryPriceAtMostAllowedNumberOfDaysOld_When_ThereIsNoExecutionSession()
    {
        // Arrange
        var prices = new Dictionary<string, PriceSeries>(StringComparer.Ordinal)
        {
            ["FRESH"] = new([new PricePoint(_date.AddDays(-90), 10)]),
            ["STALE"] = new([new PricePoint(_date.AddDays(-91), 10)]),
            ["NONE"] = new([new PricePoint(_date.AddDays(1), 10)]),
        };
        var pricing = new DatePricing(_date, prices);

        // Act
        var freshHasEntryPrice = pricing.HasEntryPrice("FRESH", MaxEntryPriceAgeDays);
        var staleHasEntryPrice = pricing.HasEntryPrice("STALE", MaxEntryPriceAgeDays);
        var noneHasEntryPrice = pricing.HasEntryPrice("NONE", MaxEntryPriceAgeDays);

        // Assert
        freshHasEntryPrice.ShouldBeTrue();
        staleHasEntryPrice.ShouldBeFalse();
        noneHasEntryPrice.ShouldBeFalse();
    }

    [Fact]
    public void Should_UseOnlySessionCloseAsTradeOrEntryPrice_When_ThereIsExecutionSession()
    {
        // Arrange
        var session = _date.AddDays(2);
        var prices = new Dictionary<string, PriceSeries>(StringComparer.Ordinal)
        {
            ["A"] = new([new PricePoint(_date.AddDays(-3), 9), new PricePoint(session, 11)]),
            ["B"] = new([new PricePoint(_date.AddDays(-3), 7), new PricePoint(session.AddDays(5), 8)]),
        };
        var pricing = new DatePricing(_date, prices, session);

        // Act
        var tradePriceOfA = pricing.TradePrice("A");
        var tradePriceOfB = pricing.TradePrice("B");
        var aHasEntryPrice = pricing.HasEntryPrice("A", MaxEntryPriceAgeDays);
        var bHasEntryPrice = pricing.HasEntryPrice("B", MaxEntryPriceAgeDays);
        var valuationPriceOfB = pricing.ValuationPrice("B");

        // Assert
        tradePriceOfA.ShouldBe(11);
        tradePriceOfB.ShouldBeNull();
        aHasEntryPrice.ShouldBeTrue();
        bHasEntryPrice.ShouldBeFalse();
        valuationPriceOfB.ShouldBe(7);
    }

    [Fact]
    public void Should_StillAcceptEntryPriceAtMostAllowedNumberOfDaysOld_When_ThereIsExecutionSession()
    {
        // Arrange
        var session = _date.AddDays(2);
        var prices = new Dictionary<string, PriceSeries>(StringComparer.Ordinal)
        {
            ["STALE"] = new([new PricePoint(_date.AddDays(-91), 10), new PricePoint(session, 11)]),
        };
        var pricing = new DatePricing(_date, prices, session);

        // Act
        var staleHasEntryPrice = pricing.HasEntryPrice("STALE", MaxEntryPriceAgeDays);

        // Assert
        staleHasEntryPrice.ShouldBeFalse();
    }

    [Fact]
    public void Should_SellHolding_When_ItIsOutsideUniverse()
    {
        // Arrange
        var book = new BacktestBook(_twoPositions, _date);
        book.Buy(_date, "A", 0.5, 10);
        var emptyMarket = new MarketSnapshot(new OrderedDictionary<string, CompanyState>(StringComparer.Ordinal));

        // Act
        ExitStep.Run(book, emptyMarket, Pricing(("A", 12)), _date);

        // Assert
        book.Holds("A").ShouldBeFalse();
        book.Result().Trades.Last().Side.ShouldBe(TradeSide.Sell);
    }

    [Fact]
    public void Should_PayCostOnBothBuyAndSell()
    {
        // Arrange
        var book = new BacktestBook(_twoPositions, _date);

        // Act
        book.Buy(_date, "A", 0.5, 10);
        var units = book.Units("A");
        book.Sell(_date, "A", 10);

        // Assert
        units.ShouldBe(0.5 / (10 * (1 + CostRate)));
        book.Cash.ShouldBe(0.5 + units * 10 * (1 - CostRate));
        book.Result().Turnover.ShouldBe(0.5 + units * 10);
    }

    [Fact]
    public void Should_TrimAboveUpperBandAndTopUpBelowLowerBand_When_Rebalancing()
    {
        // Arrange
        var book = new BacktestBook(_twoPositions, _date);
        book.Buy(_date, "A", 0.5, 10);
        book.Buy(_date, "B", 0.5, 10);
        var pricing = Pricing(("A", 20), ("B", 10));
        var target = book.Value(pricing) / 2;
        var unitsOfBBefore = book.Units("B");

        // Act
        RebalanceStep.Run(book, pricing, _twoPositions, _date);

        // Assert
        (book.Units("A") * 20).ShouldBe(target, 1e-12);
        book.Units("B").ShouldBeGreaterThan(unitsOfBBefore);
    }

    [Fact]
    public void Should_LeavePositionsAlone_When_TheyAreInsideBand()
    {
        // Arrange
        var book = new BacktestBook(_twoPositions, _date);
        book.Buy(_date, "A", 0.5, 10);
        book.Buy(_date, "B", 0.5, 10);
        var holdingsBefore = (book.Units("A"), book.Units("B"), book.Cash);
        var pricing = Pricing(("A", 11), ("B", 10));

        // Act
        RebalanceStep.Run(book, pricing, _twoPositions, _date);

        // Assert
        (book.Units("A"), book.Units("B"), book.Cash).ShouldBe(holdingsBefore);
    }

    [Fact]
    public void Should_StopEntries_When_CashFallsBelowHalfPosition()
    {
        // Arrange
        var book = new BacktestBook(_twoPositions, _date);
        var pricing = Pricing(("A", 10), ("B", 10), ("C", 10));

        // Act
        EntryStep.Run(book, [Ranked("A"), Ranked("B"), Ranked("C")], 3, pricing, _twoPositions, _date);

        // Assert
        book.Result().Buys.ShouldBe(2);
        book.Holds("C").ShouldBeFalse();
    }
}
