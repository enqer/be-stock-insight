using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;

namespace StockInsight.Features.Tests.Instruments;

public sealed class ProfitBridgeTests
{
    private static readonly DateOnly _firstPeriod = new(2024, 3, 31);

    private static ProfitBridge? BridgeOf(Func<int, Dictionary<string, double?>> valuesOfQuarter)
    {
        var companyId = Guid.CreateVersion7();
        Statement[] statements =
        [
            .. Enumerable.Range(0, 8).Select(i =>
            {
                var period = _firstPeriod.AddMonths(3 * i);
                return (Statement)TestStatements.Create<StandardStatement>(valuesOfQuarter(i), companyId, period, period.AddMonths(2), period.AddMonths(1));
            }),
        ];
        return FundamentalFormulas.ProfitBridgeOf(FundamentalTimeline.ByPublicationDay(statements)[^1]);
    }

    private static void ShouldAddUpToProfitChange(ProfitBridge bridge) =>
        (bridge.PreviousNetProfit + bridge.Factors.Sum(x => x.Amount)).ShouldBe(bridge.NetProfit, tolerance: 1e-9);

    [Fact]
    public void Should_SplitGrossMarginSymmetricallyAndSeparateOverheads_When_GrossProfitIsReported()
    {
        // Act
        var bridge = BridgeOf(i => i < 4
            ? new() { ["Revenue"] = 1000, ["GrossProfitOnSales"] = 300, ["ProfitOnSales"] = 120, ["Ebit"] = 100, ["NetProfit"] = 80 }
            : new() { ["Revenue"] = 1200, ["GrossProfitOnSales"] = 400, ["ProfitOnSales"] = 170, ["Ebit"] = 140, ["NetProfit"] = 110 });

        // Assert
        bridge.ShouldNotBeNull();
        bridge.MarginBasis.ShouldBe(MarginBasis.GrossProfitOnSales);
        bridge.Factors.Select(x => x.Kind).ShouldBe(
        [
            BridgeFactorKind.Revenue,
            BridgeFactorKind.Margin,
            BridgeFactorKind.SellingAndAdministrativeCosts,
            BridgeFactorKind.OtherOperating,
            BridgeFactorKind.FinanceAndTax,
        ]);
        bridge.Factors.Select(x => x.Amount).ShouldBe(
            [800 * (0.3 + 1600.0 / 4800) / 2, (1600.0 / 4800 - 0.3) * (4800 + 4000) / 2, -200, -40, -40], tolerance: 1e-9);
        ShouldAddUpToProfitChange(bridge);
    }

    [Fact]
    public void Should_UseMarginOnProfitOnSales_When_GrossProfitIsNotReported()
    {
        // Act
        var bridge = BridgeOf(i => i < 4
            ? new() { ["Revenue"] = 1000, ["ProfitOnSales"] = 120, ["Ebit"] = 100, ["NetProfit"] = 80 }
            : new() { ["Revenue"] = 1200, ["ProfitOnSales"] = 170, ["Ebit"] = 140, ["NetProfit"] = 110 });

        // Assert
        bridge.ShouldNotBeNull();
        bridge.MarginBasis.ShouldBe(MarginBasis.ProfitOnSales);
        bridge.Factors.Select(x => x.Kind).ShouldBe(
            [BridgeFactorKind.Revenue, BridgeFactorKind.Margin, BridgeFactorKind.OtherOperating, BridgeFactorKind.FinanceAndTax]);
        bridge.Factors[0].Amount.ShouldBe(800 * (0.12 + 680.0 / 4800) / 2, tolerance: 1e-9);
        ShouldAddUpToProfitChange(bridge);
    }

    [Fact]
    public void Should_KeepMarginProfitUnsplit_When_MarginIsNegative()
    {
        // Act
        var bridge = BridgeOf(i => i < 4
            ? new() { ["Revenue"] = 1000, ["ProfitOnSales"] = -50, ["Ebit"] = -60, ["NetProfit"] = -70 }
            : new() { ["Revenue"] = 1200, ["ProfitOnSales"] = 20, ["Ebit"] = 10, ["NetProfit"] = 5 });

        // Assert
        bridge.ShouldNotBeNull();
        bridge.Factors.Select(x => (x.Kind, x.Amount)).ShouldBe(
            [(BridgeFactorKind.MarginProfit, 280.0), (BridgeFactorKind.OtherOperating, 0.0), (BridgeFactorKind.FinanceAndTax, 20.0)]);
        ShouldAddUpToProfitChange(bridge);
    }

    [Fact]
    public void Should_SeparateDiscontinuedOperationsFromFinanceAndTax_When_SegmentIsSold()
    {
        // Act
        var bridge = BridgeOf(i => new()
        {
            ["Revenue"] = 1000,
            ["ProfitOnSales"] = 120,
            ["Ebit"] = 100,
            ["NetProfit"] = i == 7 ? 380 : 80,
            ["DiscontinuedOperations"] = i == 7 ? 300 : null,
        });

        // Assert
        bridge.ShouldNotBeNull();
        bridge.Factors.Select(x => (x.Kind, x.Amount)).ShouldBe(
        [
            (BridgeFactorKind.Revenue, 0.0),
            (BridgeFactorKind.Margin, 0.0),
            (BridgeFactorKind.OtherOperating, 0.0),
            (BridgeFactorKind.FinanceAndTax, 0.0),
            (BridgeFactorKind.DiscontinuedOperations, 300.0),
        ]);
        ShouldAddUpToProfitChange(bridge);
    }

    [Fact]
    public void Should_HaveNoBridgeRatherThanZeroEffect_When_OneQuarterLacksEbit()
    {
        // Act
        var bridge = BridgeOf(i => new() { ["Revenue"] = 1000, ["ProfitOnSales"] = 120, ["Ebit"] = i == 5 ? null : 100, ["NetProfit"] = 80 });

        // Assert
        bridge.ShouldBeNull();
    }
}
