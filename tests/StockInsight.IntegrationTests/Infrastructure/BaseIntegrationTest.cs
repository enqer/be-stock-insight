using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Aggregates.Macro.Enums;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.ValueObjects;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Persistence.Interceptors;

namespace StockInsight.IntegrationTests.Infrastructure;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest(IntegrationTestWebAppFactory factory)
{
    protected static readonly JsonSerializerOptions ApiJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected HttpClient CreateClient(TestUser? user = null, string audience = TestJwt.ApiAudience)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme, TestJwt.Create(user ?? TestUser.Default, audience));
        return client;
    }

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

    protected async Task<string> SeedIndexOrCurrencyAsync(InstrumentKind kind)
    {
        var ticker = UniqueTicker();
        await SeedAsync(dbContext => dbContext.Instruments.Add(
            kind == InstrumentKind.Index ? Instrument.Index(new Ticker(ticker), ticker) : Instrument.Currency(new Ticker(ticker), ticker)));
        return ticker;
    }

    protected async Task<TestUser> SeedUserAsync()
    {
        var user = TestUser.Unique();
        await SeedAsync(dbContext => dbContext.Users.Add(User.Create(user.Id, user.UserName, user.Email, DateTimeOffset.UtcNow)));
        return user;
    }

    protected async Task<Guid> SeedPortfolioAsync(TestUser owner, Action<Portfolio> recordHistory)
    {
        var portfolio = Portfolio.Create("Portfel testowy", owner.Id);
        recordHistory(portfolio);
        await SeedAsync(dbContext => dbContext.Portfolios.Add(portfolio));
        return portfolio.Id;
    }

    protected async Task<Guid> InstrumentIdAsync(string ticker)
    {
        await using var dbContext = CreateDbContext();
        var symbol = new Ticker(ticker);
        return await dbContext.Instruments.Where(x => x.Ticker == symbol).Select(x => x.Id).SingleAsync(TestContext.Current.CancellationToken);
    }

    protected async Task AddStatementsAsync(string ticker, Func<Guid, IEnumerable<Statement>> statementsOf)
    {
        await using var dbContext = CreateDbContext();
        var symbol = new Ticker(ticker);
        var companyId = await dbContext.Instruments.Where(x => x.Ticker == symbol).Select(x => x.CompanyId!.Value).SingleAsync(TestContext.Current.CancellationToken);
        dbContext.Statements.AddRange(statementsOf(companyId));
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    protected async Task RenameStockAsync(string ticker, string newTicker)
    {
        await using var dbContext = CreateDbContext();
        var symbol = new Ticker(ticker);
        var stock = await dbContext.Instruments.SingleAsync(x => x.Ticker == symbol, TestContext.Current.CancellationToken);
        stock.Rename(new Ticker(newTicker), StockName(newTicker));
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    protected async Task<(Guid BetaIndexId, Guid RiskFreeRateId)> EnsureBetaIndexAndRiskFreeRateAsync()
    {
        await using var dbContext = CreateDbContext();
        var cancellationToken = TestContext.Current.CancellationToken;
        var indexTicker = new Ticker(MarketConstants.BetaIndexTicker);
        var betaIndex = await dbContext.Instruments.SingleOrDefaultAsync(x => x.Ticker == indexTicker, cancellationToken);
        if (betaIndex is null)
        {
            betaIndex = Instrument.Index(indexTicker, MarketConstants.BetaIndexTicker);
            dbContext.Instruments.Add(betaIndex);
        }

        var riskFreeRate = await dbContext.MacroIndicators.SingleOrDefaultAsync(
            x => x.Country == RiskFreeRateIndicator.Country && x.Code == RiskFreeRateIndicator.TenYearBondYieldCode, cancellationToken);
        if (riskFreeRate is null)
        {
            riskFreeRate = MacroIndicator.Create(RiskFreeRateIndicator.Country, RiskFreeRateIndicator.TenYearBondYieldCode);
            riskFreeRate.Describe("Rentowność obligacji skarbowych 10-letnich", MacroIndicatorKind.Rate, MacroUnit.Percent);
            dbContext.MacroIndicators.Add(riskFreeRate);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (betaIndex.Id, riskFreeRate.Id);
    }

    protected async Task SeedAsync(Action<AppDbContext> addEntities)
    {
        await using var dbContext = CreateDbContext();
        addEntities(dbContext);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    protected AppDbContext CreateDbContext(TimeProvider? time = null) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(factory.ConnectionString)
            .AddInterceptors(new AuditableInterceptor(time ?? TimeProvider.System, () => User.SystemId))
            .Options);

    protected async Task<int> ImportMacroAsync(TimeProvider time, string country, string code, IReadOnlyList<(DateOnly Period, double Value)> points)
    {
        await using var dbContext = CreateDbContext();
        var series = new Dictionary<string, IReadOnlyList<(DateOnly Period, double Value)>> { [code] = points };
        return await new MacroIndicatorsImport(dbContext, time).ImportAsync(country, series, TestContext.Current.CancellationToken);
    }

    protected static string UniqueCode(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..12].ToUpperInvariant();
}
