using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.CostOfCapital;

public sealed class WaccTests
{
    [Fact]
    public void Should_ReturnNoCostOfCapital_When_EquityIsNotPositive()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Revenue, TestQuarters.Repeat(100, 4)), (x => x.Equity, TestQuarters.Repeat(0, 4))]);

        // Act
        var result = Wacc.At(sheet, 3, 0.02, 1.0);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void Should_ReturnNoCostOfCapital_When_RevenueIsMissing()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Revenue, TestQuarters.Repeat(null, 4)), (x => x.Equity, TestQuarters.Repeat(50, 4))]);

        // Act
        var result = Wacc.At(sheet, 3, 0.02, 1.0);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void Should_ReproduceWaccFromComponents_When_CompanyHasDebtAndEquity()
    {
        // Arrange
        var sheet = TestQuarters.With(
        [
            (x => x.Revenue, TestQuarters.Repeat(1000, 8)),
            (x => x.Equity, TestQuarters.Repeat(400, 8)),
            (x => x.LongTermBorrowings, TestQuarters.Repeat(100, 8)),
            (x => x.FinancialExpenses, TestQuarters.Repeat(-2, 8)),
        ]);

        // Act
        var result = Wacc.At(sheet, 7, 0.02, 0.8)!;
        var components = result.Components;

        // Assert
        var costOfEquity = 0.02 + 0.055 * 0.8 * (1 + 0.81 * 0.25);
        components.DebtWeight.ShouldBe(0.2, 1e-12);
        components.CostOfDebt.ShouldBe(0.08, 1e-12);
        components.CostOfEquity.ShouldBe(costOfEquity, 1e-12);
        result.Rate.ShouldBe(0.8 * costOfEquity + 0.2 * 0.08 * (1 - 0.19), 1e-12);
    }

    [Fact]
    public void Should_ReplaceCostOfDebtWithRiskFreePlusThreePoints_When_CostOfDebtIsImplausible()
    {
        // Arrange
        var sheet = TestQuarters.With(
        [
            (x => x.Revenue, TestQuarters.Repeat(1000, 4)),
            (x => x.Equity, TestQuarters.Repeat(400, 4)),
            (x => x.LongTermBorrowings, TestQuarters.Repeat(100, 4)),
            (x => x.FinancialExpenses, TestQuarters.Repeat(-20, 4)),
        ]);

        // Act
        var result = Wacc.At(sheet, 3, 0.02, 0.8)!;

        // Assert
        result.Components.CostOfDebt.ShouldBe(0.05, 1e-12);
    }
}
