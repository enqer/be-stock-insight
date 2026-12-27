using System.Net;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Enums;
using StockInsight.Domain.Tests.Builders;
using StockInsight.Features.Instruments.GetInstrumentAssessment;
using StockInsight.Features.Instruments.GetInstrumentAssessment.Enums;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Instruments;

public sealed class GetInstrumentAssessmentTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _fetchedAt = new(2025, 9, 1);
    private static readonly DateOnly _rejectedCompanyMarketDataDay = new(2010, 1, 4);
    private static readonly DateOnly _assessedCompanyMarketDataDay = new(2010, 1, 5);

    [Fact]
    public async Task Should_ReturnNotFound_When_TickerIsUnknown()
    {
        // Arrange
        using var client = CreateClient();

        // Act
        var response = await client.GetAsync($"/instruments/{UniqueTicker()}/assessment", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Should_ReportBankWithoutRunningTheModel_When_CompanyIsBank()
    {
        // Arrange
        var ticker = await SeedStockAsync(FinancialProfile.Bank, _ => []);

        // Act
        var assessment = await AssessmentOfAsync(ticker);

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.Bank);
        assessment.RejectionStage.ShouldBeNull();
        assessment.LatestDecision.ShouldBeNull();
    }

    [Fact]
    public async Task Should_ReportRejectionStageAndDetail_When_CompanyHasTooFewQuarters()
    {
        // Arrange
        await SeedMarketDataAsync(_rejectedCompanyMarketDataDay);
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId =>
            [
                TestStatements.Create<StandardStatement>(null, companyId, new DateOnly(2025, 3, 31), _fetchedAt, new DateOnly(2025, 5, 15)),
                TestStatements.Create<StandardStatement>(null, companyId, new DateOnly(2025, 6, 30), _fetchedAt, new DateOnly(2025, 8, 15)),
            ]);

        // Act
        var assessment = await AssessmentOfAsync(ticker);

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.Rejected);
        assessment.RejectionStage.ShouldBe(RejectionStage.TooFewPeriodsInSource);
        assessment.RejectionDetail.ShouldBe("za krótki szereg (2 okresów)");
        assessment.LatestDecision.ShouldBeNull();
        assessment.History.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_AssessLatestDecisionAndListWholeHistory_When_ModelAcceptsCompany()
    {
        // Arrange
        await SeedMarketDataAsync(_assessedCompanyMarketDataDay);
        var publicationDates = Enumerable.Range(0, 12).Select(i => new DateOnly(2022, 3, 31).AddMonths(3 * i).AddDays(45)).ToList();
        var ticker = await SeedStockAsync(
            FinancialProfile.Standard,
            companyId => publicationDates.Select(x => (Statement)TestStatements.Create<StandardStatement>(
                new() { ["Shares"] = 1_000_000 }, companyId, x.AddDays(-45), _fetchedAt, x)));

        // Act
        var assessment = await AssessmentOfAsync(ticker);

        // Assert
        assessment.Status.ShouldBe(AssessmentStatus.Assessed);
        assessment.History.Select(x => x.PublicationDate).ShouldBe(publicationDates);
        var latest = assessment.LatestDecision.ShouldNotBeNull();
        var lastPoint = assessment.History[^1];
        (latest.PeriodLabel, latest.PublicationDate, latest.GateReason).ShouldBe((lastPoint.PeriodLabel, lastPoint.PublicationDate, lastPoint.GateReason));
        latest.Conditions.Count.ShouldBe(6);
    }

    private async Task SeedMarketDataAsync(DateOnly day)
    {
        var (betaIndexId, referenceRateId) = await EnsureBetaIndexAndReferenceRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.Add(DailyPrice.Create(betaIndexId, day, 1000, volume: null));
            dbContext.MacroIndicatorValues.Add(MacroIndicatorValue.Create(referenceRateId, day, day, 5.0));
        });
    }

    private async Task<GetInstrumentAssessment.Response> AssessmentOfAsync(string ticker)
    {
        using var client = CreateClient();
        var assessment = await client.GetFromJsonAsync<GetInstrumentAssessment.Response>(
            $"/instruments/{ticker}/assessment", ApiJson, TestContext.Current.CancellationToken);
        return assessment.ShouldNotBeNull();
    }
}
