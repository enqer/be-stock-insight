using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Instruments.GetInstrument;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnLastAndPreviousClose_When_StockHasPrices()
    {
        // Arrange
        var lastSession = new DateOnly(2026, 3, 20);
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            _ => [],
            (lastSession.AddDays(-2), 10),
            (lastSession.AddDays(-1), 11),
            (lastSession, 12));
        using var client = CreateClient();

        // Act
        var instrument = await client.GetFromJsonAsync<GetInstrument.Response>(
            $"/instruments/{ticker.ToLowerInvariant()}", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        instrument.ShouldNotBeNull();
        instrument.Ticker.ShouldBe(ticker);
        instrument.Kind.ShouldBe(InstrumentKind.Stock);
        instrument.FinancialProfile.ShouldBe(FinancialProfile.Standard);
        instrument.Date.ShouldBe(lastSession);
        instrument.Close.ShouldBe(12);
        instrument.PreviousClose.ShouldBe(11);
    }

    [Fact]
    public async Task Should_HaveNoFinancialProfile_When_InstrumentIsIndex()
    {
        // Arrange
        var ticker = UniqueTicker();
        await SeedAsync(dbContext => dbContext.Instruments.Add(Instrument.Index(new Ticker(ticker), ticker)));
        using var client = CreateClient();

        // Act
        var instrument = await client.GetFromJsonAsync<GetInstrument.Response>(
            $"/instruments/{ticker}", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        instrument.ShouldNotBeNull();
        instrument.Kind.ShouldBe(InstrumentKind.Index);
        instrument.FinancialProfile.ShouldBeNull();
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_TickerIsUnknown()
    {
        // Arrange
        using var client = CreateClient();

        // Act
        var response = await client.GetAsync($"/instruments/{UniqueTicker()}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.NotFound);
    }
}
