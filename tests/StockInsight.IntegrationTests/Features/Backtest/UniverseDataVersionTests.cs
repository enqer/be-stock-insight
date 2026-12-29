using Microsoft.Extensions.DependencyInjection;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Backtest.SimulatePortfolio.Models;
using StockInsight.Infrastructure.Persistence;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Backtest;

public sealed class UniverseDataVersionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    [Fact]
    public async Task Should_ChangeVersion_When_StockTickerIsRenamed()
    {
        // Arrange
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var before = await VersionAsync();

        // Act
        await RenameStockAsync(ticker, UniqueTicker());

        // Assert
        (await VersionAsync()).ShouldNotBe(before);
    }

    [Theory]
    [InlineData("statement")]
    [InlineData("stock price")]
    [InlineData("index price")]
    [InlineData("macro value")]
    public async Task Should_ChangeVersion_When_UniverseDataIsAdded(string data)
    {
        // Arrange
        var stockTicker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        var stockId = await InstrumentIdAsync(stockTicker);
        var indexId = await InstrumentIdAsync(await SeedIndexOrCurrencyAsync(InstrumentKind.Index));
        var macroCode = UniqueCode("V");
        await ImportMacroAsync(TimeProvider.System, "PL", macroCode, [(new DateOnly(2026, 1, 31), 1.0)]);
        var before = await VersionAsync();

        // Act
        await AddAsync(data, stockTicker, stockId, indexId, macroCode);

        // Assert
        (await VersionAsync()).ShouldNotBe(before);
    }

    [Fact]
    public async Task Should_KeepVersion_When_OnlyCurrencyPriceIsAdded()
    {
        // Arrange
        var currencyId = await InstrumentIdAsync(await SeedIndexOrCurrencyAsync(InstrumentKind.Currency));
        var before = await VersionAsync();

        // Act
        await SeedAsync(dbContext => dbContext.DailyPrices.Add(DailyPrice.Create(currencyId, new DateOnly(2026, 12, 1), 4.2, volume: null)));

        // Assert
        (await VersionAsync()).ShouldBe(before);
    }

    private Task AddAsync(string data, string stockTicker, Guid stockId, Guid indexId, string macroCode) =>
        data switch
        {
            "statement" => AddStatementsAsync(
                stockTicker, companyId => [TestStatements.Create<StandardStatement>(null, companyId, new DateOnly(2026, 3, 31), new DateOnly(2026, 5, 20), new DateOnly(2026, 5, 15))]),
            "stock price" => SeedAsync(dbContext => dbContext.DailyPrices.Add(DailyPrice.Create(stockId, new DateOnly(2026, 12, 1), 10, volume: null))),
            "index price" => SeedAsync(dbContext => dbContext.DailyPrices.Add(DailyPrice.Create(indexId, new DateOnly(2026, 12, 1), 1000, volume: null))),
            "macro value" => ImportMacroAsync(TimeProvider.System, "PL", macroCode, [(new DateOnly(2026, 1, 31), 1.0), (new DateOnly(2026, 2, 28), 2.0)]),
            _ => throw new ArgumentOutOfRangeException(nameof(data), data, "unknown universe data"),
        };

    private Task<UniverseDataVersion?> VersionAsync() =>
        _factory.Services.GetRequiredService<ISqlRepository>().QuerySingleOrDefaultAsync<UniverseDataVersion>(
            UniverseDataVersion.Sql, UniverseDataVersion.Parameters, TestContext.Current.CancellationToken);
}
