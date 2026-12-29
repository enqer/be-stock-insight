using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetInstrumentStatements;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentStatementsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _fetchedAt = new(2026, 10, 1);
    private static readonly DateOnly _firstQuarter = new(2026, 3, 31);
    private static readonly DateOnly _secondQuarter = new(2026, 6, 30);

    [Fact]
    public async Task Should_ReturnFilledFieldsUnderTheirJsonNames_When_SomeFieldsAreMissing()
    {
        // Arrange
        var publishedAt = new DateOnly(2026, 5, 15);
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId =>
            [
                TestStatements.Create<StandardStatement>(
                    new() { ["NetProfit"] = 768, ["ShortTermLeaseLiabilities"] = 0, ["Revenue"] = null },
                    companyId, _firstQuarter, _fetchedAt, publishedAt),
            ]);

        // Act
        var statements = await GetStatementsAsync(ticker);

        // Assert
        var statement = statements.ShouldHaveSingleItem();
        statement.Period.ShouldBe(_firstQuarter);
        statement.PublishedAt.ShouldBe(publishedAt);
        statement.Items.ShouldBe(new Dictionary<string, double> { ["netProfit"] = 768, ["shortTermLeaseLiabilities"] = 0 }, ignoreOrder: true);
    }

    [Fact]
    public async Task Should_ReturnOneRowPerQuarterNewestFirst_When_CompanyHasTwoQuarters()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId =>
            [
                TestStatements.Create<StandardStatement>(new() { ["Revenue"] = 1 }, companyId, _firstQuarter, _fetchedAt, _firstQuarter.AddDays(45)),
                TestStatements.Create<StandardStatement>(new() { ["Revenue"] = 2 }, companyId, _secondQuarter, _fetchedAt, _secondQuarter.AddDays(45)),
            ]);

        // Act
        var statements = await GetStatementsAsync(ticker);

        // Assert
        statements.Select(x => x.Period).ShouldBe([_secondQuarter, _firstQuarter]);
    }

    [Fact]
    public async Task Should_ReturnBankItems_When_CompanyIsBank()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Bank,
            companyId =>
            [
                TestStatements.Create<BankStatement>(new() { ["NetInterestIncome"] = 5 }, companyId, _firstQuarter, _fetchedAt, _firstQuarter.AddDays(45)),
            ]);

        // Act
        var statements = await GetStatementsAsync(ticker);

        // Assert
        var items = statements.ShouldHaveSingleItem().Items;
        items.Keys.ShouldContain("netInterestIncome");
        items.Keys.ShouldNotContain("revenue");
    }

    [Fact]
    public async Task Should_ShowNewestVersionOfPeriodAndSkipReportsAnnouncedAfterFetch_When_PeriodWasCorrected()
    {
        // Arrange
        const double correctedRevenue = 2;
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId =>
            [
                Version(companyId, _firstQuarter, fetchedAt: new DateOnly(2026, 5, 1), publishedAt: null, revenue: 1),
                Version(companyId, _firstQuarter, fetchedAt: new DateOnly(2026, 6, 1), publishedAt: null, correctedRevenue),
                Version(companyId, _secondQuarter, fetchedAt: new DateOnly(2026, 7, 1), publishedAt: new DateOnly(2026, 8, 20), revenue: 3),
            ]);

        // Act
        var statements = await GetStatementsAsync(ticker);

        // Assert
        var statement = statements.ShouldHaveSingleItem();
        statement.Period.ShouldBe(_firstQuarter);
        statement.Items["revenue"].ShouldBe(correctedRevenue);
    }

    private static StandardStatement Version(Guid companyId, DateOnly period, DateOnly fetchedAt, DateOnly? publishedAt, double revenue) =>
        TestStatements.Create<StandardStatement>(new() { ["Revenue"] = revenue }, companyId, period, fetchedAt, publishedAt);

    private async Task<List<GetInstrumentStatements.Response>> GetStatementsAsync(string ticker)
    {
        using var client = CreateClient();
        var statements = await client.GetFromJsonAsync<List<GetInstrumentStatements.Response>>(
            $"/instruments/{ticker}/statements", ApiJson, TestContext.Current.CancellationToken);
        return statements.ShouldNotBeNull();
    }
}
