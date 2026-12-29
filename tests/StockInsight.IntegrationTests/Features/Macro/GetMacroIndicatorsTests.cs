using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Features.Macro.GetMacroIndicators;
using StockInsight.IntegrationTests.Infrastructure;
using StockInsight.Tests.Shared;

namespace StockInsight.IntegrationTests.Features.Macro;

public sealed class GetMacroIndicatorsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly FixedTime _monday = new(new DateOnly(2026, 11, 2));
    private static readonly FixedTime _tuesday = new(new DateOnly(2026, 11, 3));

    [Fact]
    public async Task Should_TakeLatestPeriodAndPreviousOneFromTheirNewestVersions_When_PreviousPeriodWasCorrected()
    {
        // Arrange
        const string country = "QA";
        var march = new DateOnly(2026, 3, 31);
        var april = new DateOnly(2026, 4, 30);
        var may = new DateOnly(2026, 5, 29);
        await ImportMacroAsync(_monday, country, "LATEST", [(march, 1.0), (april, 2.0), (may, 3.0)]);
        await ImportMacroAsync(_tuesday, country, "LATEST", [(march, 1.0), (april, 2.5), (may, 3.0)]);

        // Act
        var indicators = await GetIndicatorsAsync(country.ToLowerInvariant());

        // Assert
        var indicator = indicators.ShouldHaveSingleItem();
        indicator.Code.ShouldBe("LATEST");
        indicator.Period.ShouldBe(may);
        indicator.Value.ShouldBe(3.0);
        indicator.PreviousValue.ShouldBe(2.5);
        indicator.RecentValues.ShouldBe([1.0, 2.5, 3.0]);
    }

    [Fact]
    public async Task Should_StartRecentValuesFromSameMonthYearBeforeLatestPeriod_When_HistoryIsLongerThanYear()
    {
        // Arrange
        const string country = "QB";
        await ImportMacroAsync(
            _monday,
            country,
            "YEAR",
            [(new DateOnly(2025, 9, 30), 0.5), (new DateOnly(2025, 10, 29), 1.0), (new DateOnly(2026, 9, 30), 1.5), (new DateOnly(2026, 10, 30), 2.0)]);

        // Act
        var indicators = await GetIndicatorsAsync(country);

        // Assert
        var indicator = indicators.ShouldHaveSingleItem();
        indicator.Period.ShouldBe(new DateOnly(2026, 10, 30));
        indicator.Value.ShouldBe(2.0);
        indicator.PreviousValue.ShouldBe(1.5);
        indicator.RecentValues.ShouldBe([1.0, 1.5, 2.0]);
    }

    [Fact]
    public async Task Should_HaveNoValueRatherThanZero_When_IndicatorHasNoValues()
    {
        // Arrange
        const string country = "QC";
        await SeedAsync(dbContext => dbContext.MacroIndicators.Add(MacroIndicator.Create(country, "EMPTY")));

        // Act
        var indicators = await GetIndicatorsAsync(country);

        // Assert
        var indicator = indicators.ShouldHaveSingleItem();
        indicator.Period.ShouldBeNull();
        indicator.Value.ShouldBeNull();
        indicator.PreviousValue.ShouldBeNull();
        indicator.RecentValues.ShouldBeEmpty();
    }

    private async Task<List<GetMacroIndicators.Response>> GetIndicatorsAsync(string country)
    {
        using var client = CreateClient();
        var indicators = await client.GetFromJsonAsync<List<GetMacroIndicators.Response>>(
            $"/macro-indicators?country={country}", ApiJson, TestContext.Current.CancellationToken);
        return indicators.ShouldNotBeNull();
    }
}
