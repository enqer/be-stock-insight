using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.ValueObjects;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Persistence.Interceptors;

namespace StockInsight.IntegrationTests.Infrastructure;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest(IntegrationTestWebAppFactory factory)
{
    protected static readonly JsonSerializerOptions ApiJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected HttpClient CreateClient() => factory.CreateClient();

    protected static string UniqueTicker() => $"T{Guid.NewGuid():N}"[..10].ToUpperInvariant();

    protected static string StockName(string ticker) => $"Spółka {ticker}";

    protected async Task<string> SeedStockAsync(
        FinancialProfile profile, Func<Guid, IEnumerable<Statement>> statementsOf, params (DateOnly Date, double Close)[] closes)
    {
        var ticker = UniqueTicker();
        await SeedAsync(dbContext =>
        {
            var company = Company.Create(ticker.ToLowerInvariant(), profile);
            var stock = Instrument.Stock(company.Id, new Ticker(ticker), StockName(ticker), $"PL{ticker}");
            dbContext.Companies.Add(company);
            dbContext.Instruments.Add(stock);
            dbContext.Statements.AddRange(statementsOf(company.Id));
            dbContext.DailyPrices.AddRange(closes.Select(x => DailyPrice.Create(stock.Id, x.Date, x.Close, volume: null)));
        });
        return ticker;
    }

    protected async Task SeedAsync(Action<AppDbContext> addEntities)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        addEntities(dbContext);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    protected AppDbContext CreateDbContext(TimeProvider? time = null) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(factory.ConnectionString)
            .AddInterceptors(new AuditableInterceptor(time ?? TimeProvider.System))
            .Options);

    protected async Task<int> ImportMacroAsync(TimeProvider time, string country, string code, IReadOnlyList<(DateOnly Period, double Value)> points)
    {
        await using var dbContext = CreateDbContext();
        var series = new Dictionary<string, IReadOnlyList<(DateOnly Period, double Value)>> { [code] = points };
        return await new MacroIndicatorsImport(dbContext, time).ImportAsync(country, series, TestContext.Current.CancellationToken);
    }

    protected static string UniqueCode(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..12].ToUpperInvariant();
}
