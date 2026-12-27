using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Instruments.GetInstrumentTrend;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentTrendTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _asOf = new(2030, 1, 31);

    [Fact]
    public async Task Should_MeasureMonthReturnAgainstMarketMedian_When_StockTradedInLastMonth()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            _ => [],
            (_asOf.AddDays(-40), 100.0),
            (_asOf.AddDays(-20), 110.0),
            (_asOf, 121.0));
        using var client = CreateClient();

        // Act
        var response = await client.GetFromJsonAsync<GetInstrumentTrend.Response>(
            $"/instruments/{ticker}/trend", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        response.ShouldNotBeNull();
        var trend = response.Trend.ShouldNotBeNull();
        trend.AsOf.ShouldBe(_asOf);
        trend.ReturnLastMonth.ShouldNotBeNull().ShouldBe(0.21, tolerance: 1e-12);
        trend.TrendRatio.ShouldBeNull();
        response.MarketReturnLastMonth.ShouldNotBeNull().ShouldBe(0.21, tolerance: 1e-12);
    }

    [Fact]
    public async Task Should_LeaveStockOutOfMarketMedian_When_ItHasNoCloseWithinTenDaysBeforeMonthAgo()
    {
        // Arrange
        var asOf = new DateOnly(2031, 1, 31);
        var tradedTicker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (asOf.AddDays(-30), 100.0), (asOf, 110.0));
        var suspendedTicker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (asOf.AddDays(-60), 100.0), (asOf, 300.0));
        using var client = CreateClient();

        // Act
        var traded = await client.GetFromJsonAsync<GetInstrumentTrend.Response>(
            $"/instruments/{tradedTicker}/trend", ApiJson, TestContext.Current.CancellationToken);
        var suspended = await client.GetFromJsonAsync<GetInstrumentTrend.Response>(
            $"/instruments/{suspendedTicker}/trend", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        traded.ShouldNotBeNull().MarketReturnLastMonth.ShouldNotBeNull().ShouldBe(0.10, tolerance: 1e-12);
        suspended.ShouldNotBeNull().Trend.ShouldNotBeNull().ReturnLastMonth.ShouldBeNull();
    }

    [Fact]
    public async Task Should_LeaveStockOutOfMarketMedian_When_ItsLatestCloseIsOlderThanTenDays()
    {
        // Arrange
        var asOf = new DateOnly(2032, 1, 31);
        var tradedTicker = await SeedStockAsync(FinancialProfile.Standard, _ => [], (asOf.AddDays(-30), 100.0), (asOf, 110.0));
        await SeedStockAsync(FinancialProfile.Standard, _ => [], (asOf.AddDays(-35), 100.0), (asOf.AddDays(-25), 200.0));
        using var client = CreateClient();

        // Act
        var traded = await client.GetFromJsonAsync<GetInstrumentTrend.Response>(
            $"/instruments/{tradedTicker}/trend", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        traded.ShouldNotBeNull().MarketReturnLastMonth.ShouldNotBeNull().ShouldBe(0.10, tolerance: 1e-12);
    }
}
