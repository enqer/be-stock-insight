using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital.Enums;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Capital;

public sealed class DebtTests
{
    [Fact]
    public void Should_UseBreakdown_When_BreakdownIsPositive()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.LongTermBorrowings, [100]), (x => x.ShortTermLeaseLiabilities, [20]), (x => x.LongTermBonds, [5]), (x => x.NonCurrentLiabilities, [900])]);

        // Act
        var result = Debt.At(sheet, 0);

        // Assert
        result.ShouldBe(new DebtValue(125, DebtSource.Breakdown));
    }

    [Fact]
    public void Should_FallBackToLongTermLiabilitiesAndReportAggregateSource_When_BreakdownIsZero()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.LongTermBorrowings, [0]), (x => x.ShortTermBorrowings, [0]), (x => x.NonCurrentLiabilities, [300])]);

        // Act
        var result = Debt.At(sheet, 0);

        // Assert
        result.ShouldBe(new DebtValue(300, DebtSource.Aggregate));
    }

    [Fact]
    public void Should_ReportNoneSourceNotSilentZeroBreakdown_When_NothingIsKnown()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.NonCurrentLiabilities, [null])]);

        // Act
        var result = Debt.At(sheet, 0);

        // Assert
        result.Source.ShouldBe(DebtSource.None);
    }

    [Fact]
    public void Should_ReturnZeroBreakdown_When_BreakdownAndLongTermLiabilitiesAreKnownZeros()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.LongTermBorrowings, [0]), (x => x.NonCurrentLiabilities, [0])]);

        // Act
        var result = Debt.At(sheet, 0);

        // Assert
        result.ShouldBe(new DebtValue(0, DebtSource.Breakdown));
    }
}
