using System.Net;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.GetInstrumentProfitBridge;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentProfitBridgeTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _firstPeriod = new(2024, 3, 31);
    private static readonly DateOnly _fetchedAt = new(2026, 4, 1);

    [Fact]
    public async Task Should_BridgeProfitChangeOnGrossMargin_When_EightQuartersWithGrossProfitArePublished()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId => Enumerable.Range(0, 8).Select(i =>
            {
                var period = _firstPeriod.AddMonths(3 * i);
                var values = i < 4
                    ? new Dictionary<string, double?> { ["Revenue"] = 1000, ["GrossProfitOnSales"] = 300, ["ProfitOnSales"] = 120, ["Ebit"] = 100, ["NetProfit"] = 80 }
                    : new Dictionary<string, double?> { ["Revenue"] = 1200, ["GrossProfitOnSales"] = 400, ["ProfitOnSales"] = 170, ["Ebit"] = 140, ["NetProfit"] = 110 };
                return (Statement)TestStatements.Create<StandardStatement>(values, companyId, period, _fetchedAt, period.AddMonths(1));
            }));
        using var client = CreateClient();

        // Act
        var response = await client.GetFromJsonAsync<GetInstrumentProfitBridge.Response>(
            $"/instruments/{ticker}/profit-bridge", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        var bridge = response.ShouldNotBeNull().Bridge.ShouldNotBeNull();
        (bridge.Period, bridge.MarginBasis).ShouldBe((new DateOnly(2025, 12, 31), MarginBasis.GrossProfitOnSales));
        bridge.Factors.Select(x => x.Kind).ShouldBe(
        [
            BridgeFactorKind.Revenue,
            BridgeFactorKind.Margin,
            BridgeFactorKind.SellingAndAdministrativeCosts,
            BridgeFactorKind.OtherOperating,
            BridgeFactorKind.FinanceAndTax,
        ]);
        (bridge.PreviousNetProfit + bridge.Factors.Sum(x => x.Amount)).ShouldBe(bridge.NetProfit, tolerance: 1e-9);
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_TickerIsUnknown()
    {
        // Arrange
        using var client = CreateClient();

        // Act
        var response = await client.GetAsync($"/instruments/{UniqueTicker()}/profit-bridge", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
