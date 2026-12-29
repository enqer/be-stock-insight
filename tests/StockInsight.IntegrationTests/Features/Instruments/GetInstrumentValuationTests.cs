using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetInstrumentValuation;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentValuationTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const double Shares = 1_000_000;
    private const double Close = 20;
    private const double ZlotyPerStatementUnit = 1000;
    private static readonly DateOnly _fetchedAt = new(2026, 4, 1);
    private static readonly DateOnly _thirdQuarterPublished = new(2025, 11, 15);
    private static readonly DateOnly _fourthQuarterPublished = new(2026, 3, 20);

    private static readonly (DateOnly Period, DateOnly PublishedAt)[] _quarters =
    [
        (new DateOnly(2025, 3, 31), new DateOnly(2025, 5, 15)),
        (new DateOnly(2025, 6, 30), new DateOnly(2025, 8, 15)),
        (new DateOnly(2025, 9, 30), _thirdQuarterPublished),
        (new DateOnly(2025, 12, 31), _fourthQuarterPublished),
    ];

    [Fact]
    public async Task Should_ReturnPriceToEarnings_When_FourthQuarterReportIsPublished()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_ => new() { ["Shares"] = Shares, ["NetProfit"] = 1000 }),
            (_fourthQuarterPublished.AddDays(-1), Close),
            (_fourthQuarterPublished, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.PriceToEarnings);

        // Assert
        ValueOn(valuation, _fourthQuarterPublished.AddDays(-1)).ShouldBeNull();
        ValueOn(valuation, _fourthQuarterPublished).ShouldBe(Close * Shares / (4 * 1000 * ZlotyPerStatementUnit));
    }

    [Fact]
    public async Task Should_OfferOnlyPriceMultiples_When_CompanyIsABank()
    {
        // Arrange
        var ticker = await SeedStockAsync(FinancialProfile.Bank, _ => []);

        // Act
        var valuation = await GetValuationAsync(ticker);

        // Assert
        valuation.AvailableMultiples.ShouldBe([ValuationMultiple.PriceToEarnings, ValuationMultiple.PriceToBook, ValuationMultiple.DividendYield]);
    }

    [Fact]
    public async Task Should_ReturnNoPoints_When_MultipleIsNotAvailableForBank()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Bank,
            companyId => [TestStatements.Create<BankStatement>(new() { ["Shares"] = Shares }, companyId, _quarters[0].Period, _fetchedAt, _quarters[0].PublishedAt)],
            (_quarters[0].PublishedAt, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.EnterpriseValueToEbitda);

        // Assert
        valuation.Multiple.ShouldBe(ValuationMultiple.EnterpriseValueToEbitda);
        valuation.Points.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_ReturnFirstAvailableMultiple_When_MultipleIsNotRequested()
    {
        // Arrange
        var ticker = await SeedStockAsync(FinancialProfile.Standard, _ => []);

        // Act
        var valuation = await GetValuationAsync(ticker);

        // Assert
        valuation.Multiple.ShouldBe(ValuationMultiple.PriceToEarnings);
        valuation.AvailableMultiples.Count.ShouldBe(8);
    }

    private static Statement Quarter(Guid companyId, DateOnly period, DateOnly publishedAt, Dictionary<string, double?> values) =>
        TestStatements.Create<StandardStatement>(values, companyId, period, _fetchedAt, publishedAt);

    private static Func<Guid, IEnumerable<Statement>> QuartersWith(Func<int, Dictionary<string, double?>> valuesOfQuarter) =>
        companyId => _quarters.Select((x, i) => Quarter(companyId, x.Period, x.PublishedAt, valuesOfQuarter(i)));

    private static double? ValueOn(GetInstrumentValuation.Response valuation, DateOnly day) =>
        valuation.Points.Single(x => x.Date == day).Value;

    private async Task<GetInstrumentValuation.Response> GetValuationAsync(string ticker, ValuationMultiple? multiple = null)
    {
        using var client = CreateClient();
        var query = multiple is null ? string.Empty : $"?multiple={multiple}";

        var valuation = await client.GetFromJsonAsync<GetInstrumentValuation.Response>(
            $"/instruments/{ticker}/valuation{query}", ApiJson, TestContext.Current.CancellationToken);

        return valuation.ShouldNotBeNull();
    }
}
