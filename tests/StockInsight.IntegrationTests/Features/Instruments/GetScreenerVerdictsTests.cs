using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetInstrumentAssessment;
using StockInsight.Features.Instruments.GetScreenerVerdicts;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetScreenerVerdictsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _fetchedAt = new(2025, 9, 1);

    [Fact]
    public async Task Should_GiveSameVerdictAsCompanyAssessment_When_ModelAcceptsCompany()
    {
        // Arrange
        await SeedMarketDataAsync(new DateOnly(2010, 1, 8));
        var ticker = await SeedAcceptedCompanyAsync();
        using var client = CreateClient();

        // Act
        var verdicts = await VerdictsAsync(client);
        var assessment = await client.GetFromJsonAsync<GetInstrumentAssessment.Response>(
            $"/instruments/{ticker}/assessment", ApiJson, TestContext.Current.CancellationToken);

        // Assert
        var latestDecision = assessment.ShouldNotBeNull().LatestDecision.ShouldNotBeNull();
        verdicts.Where(x => x.Ticker == ticker).ShouldHaveSingleItem().GateReason.ShouldBe(latestDecision.GateReason);
    }

    [Fact]
    public async Task Should_LeaveCompanyOut_When_ModelRejectsIt()
    {
        // Arrange
        await SeedMarketDataAsync(new DateOnly(2010, 1, 11));
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId => [TestStatements.Create<StandardStatement>(null, companyId, new DateOnly(2025, 3, 31), _fetchedAt, new DateOnly(2025, 5, 15))]);
        using var client = CreateClient();

        // Act
        var verdicts = await VerdictsAsync(client);

        // Assert
        verdicts.ShouldNotContain(x => x.Ticker == ticker);
    }

    [Fact]
    public async Task Should_IncludeCompany_When_ItsStatementsArriveAfterVerdictsWereCalculated()
    {
        // Arrange
        await SeedMarketDataAsync(new DateOnly(2010, 1, 12));
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);
        using var client = CreateClient();
        await VerdictsAsync(client);
        await AddStatementsAsync(ticker, AcceptedCompanyStatements);

        // Act
        var verdicts = await VerdictsAsync(client);

        // Assert
        verdicts.ShouldContain(x => x.Ticker == ticker);
    }

    [Fact]
    public async Task Should_ListNewTicker_When_StockIsRenamedAfterVerdictsWereCalculated()
    {
        // Arrange
        await SeedMarketDataAsync(new DateOnly(2010, 1, 13));
        var oldTicker = await SeedAcceptedCompanyAsync();
        using var client = CreateClient();
        await VerdictsAsync(client);
        var newTicker = UniqueTicker();
        await RenameStockAsync(oldTicker, newTicker);

        // Act
        var verdicts = await VerdictsAsync(client);

        // Assert
        (verdicts.Any(x => x.Ticker == oldTicker), verdicts.Any(x => x.Ticker == newTicker)).ShouldBe((false, true));
    }

    private async Task SeedMarketDataAsync(DateOnly day)
    {
        var (betaIndexId, riskFreeRateId) = await EnsureBetaIndexAndRiskFreeRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndexId, day, 1000, volume: null));
            dbContext.MacroIndicatorValues.Add(MacroIndicatorValue.Create(riskFreeRateId, day, day, 5.0));
        });
    }

    private Task<string> SeedAcceptedCompanyAsync() => SeedStockAsync(FinancialProfile.Standard, AcceptedCompanyStatements);

    private static IEnumerable<Statement> AcceptedCompanyStatements(Guid companyId) =>
        Enumerable.Range(0, 12)
            .Select(i => new DateOnly(2022, 3, 31).AddMonths(3 * i).AddDays(45))
            .Select(x => (Statement)TestStatements.Create<StandardStatement>(new() { ["Shares"] = 1_000_000 }, companyId, x.AddDays(-45), _fetchedAt, x));

    private static async Task<IReadOnlyList<GetScreenerVerdicts.Response>> VerdictsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<GetScreenerVerdicts.Response>>("/screener/verdicts", ApiJson, TestContext.Current.CancellationToken))
            .ShouldNotBeNull();
}
