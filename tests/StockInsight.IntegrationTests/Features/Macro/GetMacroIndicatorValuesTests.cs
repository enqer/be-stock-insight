using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Macro.GetMacroIndicatorValues;
using StockInsight.IntegrationTests.Infrastructure;
using StockInsight.Tests.Shared;

namespace StockInsight.IntegrationTests.Features.Macro;

public sealed class GetMacroIndicatorValuesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnHistoryOldestFirstWithNewestVersionOfEachPeriod_When_ValueWasCorrected()
    {
        // Arrange
        const string country = "QD";
        var march = new DateOnly(2026, 3, 31);
        var april = new DateOnly(2026, 4, 30);
        await ImportMacroAsync(new FixedTime(new DateOnly(2026, 11, 2)), country, "HISTORY", [(april, 2.0), (march, 1.0)]);
        await ImportMacroAsync(new FixedTime(new DateOnly(2026, 11, 3)), country, "HISTORY", [(april, 2.5), (march, 1.0)]);
        await using var dbContext = CreateDbContext();
        var indicatorId = await dbContext.MacroIndicators
            .Where(x => x.Country == country && x.Code == "HISTORY")
            .Select(x => x.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        using var client = CreateClient();

        // Act
        var values = await client.GetFromJsonAsync<List<GetMacroIndicatorValues.Response>>(
            $"/macro-indicators/{indicatorId}/values", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        values.ShouldNotBeNull();
        values.Select(x => (x.Period, x.Value)).ShouldBe([(march, 1.0), (april, 2.5)]);
    }
}
