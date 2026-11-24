using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Instruments.GetInstrumentValuation;
using StockInsight.Features.Instruments.GetInstrumentValuation.Enums;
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
    public async Task Should_ReturnNoPriceToEarnings_When_TrailingYearIsALoss()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_ => new() { ["Shares"] = Shares, ["NetProfit"] = -1000 }),
            (_fourthQuarterPublished, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.PriceToEarnings);

        // Assert
        ValueOn(valuation, _fourthQuarterPublished).ShouldBeNull();
    }

    [Fact]
    public async Task Should_AddNetDebtToMarketCap_When_ValuingByEnterpriseValue()
    {
        // Arrange
        var expectedEnterpriseValue = Close * Shares + (5000 - 1000) * ZlotyPerStatementUnit;
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_ => new() { ["Shares"] = Shares, ["Ebitda"] = 2000, ["LongTermBorrowings"] = 5000, ["Cash"] = 1000 }),
            (_fourthQuarterPublished, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.EnterpriseValueToEbitda);

        // Assert
        ValueOn(valuation, _fourthQuarterPublished).ShouldBe(expectedEnterpriseValue / (4 * 2000 * ZlotyPerStatementUnit));
    }

    [Fact]
    public async Task Should_ReturnDividendYieldInPercent_When_DividendsWerePaid()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(quarter => new() { ["Shares"] = Shares, ["Dividends"] = quarter == 3 ? -2000 : 0 }),
            (_fourthQuarterPublished, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.DividendYield);

        // Assert
        ValueOn(valuation, _fourthQuarterPublished).ShouldBe(2000 * ZlotyPerStatementUnit / (Close * Shares) * 100);
    }

    [Fact]
    public async Task Should_CountSharesInPostSplitUnits_When_SharesSplitLater()
    {
        // Arrange
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(quarter => new() { ["Shares"] = quarter == 3 ? 10 * Shares : Shares, ["Equity"] = 1000 }),
            (_thirdQuarterPublished, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.PriceToBook);

        // Assert
        ValueOn(valuation, _thirdQuarterPublished).ShouldBe(Close * 10 * Shares / (1000 * ZlotyPerStatementUnit));
    }

    [Fact]
    public async Task Should_ReturnNoPriceToEarnings_When_AQuarterIsMissing()
    {
        // Arrange
        var firstQuarterOf2026Published = new DateOnly(2026, 3, 25);
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId =>
            [
                .. QuartersWith(_ => new() { ["Shares"] = Shares, ["NetProfit"] = 1000 })(companyId).Where(x => x.Period.Month != 6),
                Quarter(companyId, new DateOnly(2026, 3, 31), firstQuarterOf2026Published, new() { ["Shares"] = Shares, ["NetProfit"] = 1000 }),
            ],
            (firstQuarterOf2026Published, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.PriceToEarnings);

        // Assert
        ValueOn(valuation, firstQuarterOf2026Published).ShouldBeNull();
    }

    [Fact]
    public async Task Should_OmitSessions_When_TheyAreBeforeTheFirstReport()
    {
        // Arrange
        var firstReportPublished = _quarters[0].PublishedAt;
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            QuartersWith(_ => new() { ["Shares"] = Shares, ["Equity"] = 1000 }),
            (firstReportPublished.AddDays(-1), Close),
            (firstReportPublished, Close));

        // Act
        var valuation = await GetValuationAsync(ticker, ValuationMultiple.PriceToBook);

        // Assert
        valuation.Points.Select(x => x.Date).ShouldBe([firstReportPublished]);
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

    [Fact]
    public async Task Should_ReturnEmptyValuation_When_TickerIsUnknown()
    {
        // Arrange
        var unknownTicker = UniqueTicker();

        // Act
        var valuation = await GetValuationAsync(unknownTicker);

        // Assert
        valuation.Multiple.ShouldBeNull();
        valuation.AvailableMultiples.ShouldBeEmpty();
        valuation.Points.ShouldBeEmpty();
    }

    private static string UniqueTicker() => $"V{Guid.NewGuid():N}"[..10].ToUpperInvariant();

    private static Statement Quarter(Guid companyId, DateOnly period, DateOnly publishedAt, Dictionary<string, double?> values) =>
        TestStatements.Create<StandardStatement>(values, companyId, period, _fetchedAt, publishedAt);

    private static Func<Guid, IEnumerable<Statement>> QuartersWith(Func<int, Dictionary<string, double?>> valuesOfQuarter) =>
        companyId => _quarters.Select((x, i) => Quarter(companyId, x.Period, x.PublishedAt, valuesOfQuarter(i)));

    private static double? ValueOn(GetInstrumentValuation.Response valuation, DateOnly day) =>
        valuation.Points.Single(x => x.Date == day).Value;

    private async Task<string> SeedStockAsync(
        FinancialProfile profile, Func<Guid, IEnumerable<Statement>> statementsOf, params (DateOnly Date, double Close)[] closes)
    {
        var ticker = UniqueTicker();
        await SeedAsync(dbContext =>
        {
            var company = Company.Create(ticker.ToLowerInvariant(), profile);
            var stock = Instrument.Stock(company.Id, new Ticker(ticker), ticker, $"PL{ticker}");
            dbContext.Companies.Add(company);
            dbContext.Instruments.Add(stock);
            dbContext.Statements.AddRange(statementsOf(company.Id));
            dbContext.DailyPrices.AddRange(closes.Select(x => DailyPrice.Create(stock.Id, x.Date, x.Close, volume: null)));
        });
        return ticker;
    }

    private async Task<GetInstrumentValuation.Response> GetValuationAsync(string ticker, ValuationMultiple? multiple = null)
    {
        using var client = CreateClient();
        var query = multiple is null ? string.Empty : $"?multiple={multiple}";

        var valuation = await client.GetFromJsonAsync<GetInstrumentValuation.Response>(
            $"/instruments/{ticker}/valuation{query}", ApiJson, TestContext.Current.CancellationToken);

        return valuation.ShouldNotBeNull();
    }
}
