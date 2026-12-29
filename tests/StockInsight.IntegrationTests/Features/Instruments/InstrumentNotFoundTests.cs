using System.Net;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class InstrumentNotFoundTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Theory]
    [InlineData("")]
    [InlineData("/prices")]
    [InlineData("/statements")]
    [InlineData("/valuation")]
    [InlineData("/assessment")]
    [InlineData("/fundamentals")]
    [InlineData("/profit-bridge")]
    [InlineData("/trend")]
    public async Task Should_ReturnNotFound_When_TickerIsUnknown(string resource)
    {
        // Arrange
        using var client = CreateClient();

        // Act
        using var response = await client.GetAsync($"/instruments/{UniqueTicker()}{resource}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/statements")]
    [InlineData("/valuation")]
    [InlineData("/assessment")]
    [InlineData("/fundamentals")]
    [InlineData("/profit-bridge")]
    public async Task Should_ReturnNotFound_When_InstrumentHasNoCompany(string resource)
    {
        // Arrange
        var indexTicker = await SeedIndexOrCurrencyAsync(InstrumentKind.Index);
        using var client = CreateClient();

        // Act
        using var response = await client.GetAsync($"/instruments/{indexTicker}{resource}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
