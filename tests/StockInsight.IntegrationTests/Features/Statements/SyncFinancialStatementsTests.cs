using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Features.Statements.SyncFinancialStatements;
using StockInsight.Infrastructure.Providers.Financial.Models;
using StockInsight.IntegrationTests.Infrastructure;
using StockInsight.Tests.Shared;

namespace StockInsight.IntegrationTests.Features.Statements;

public sealed class SyncFinancialStatementsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const int Quarters = 8;
    private const string Revenue = "Przychody";
    private static readonly FixedTime _firstSync = new(new DateOnly(2026, 11, 2));
    private static readonly FixedTime _secondSync = new(new DateOnly(2026, 11, 3));
    private static readonly DateOnly _lastFinancialUpdate = new(2026, 12, 31);

    [Fact]
    public async Task Should_StoreCompanyListingSectorAndEveryPublishedQuarter_When_CompanyIsNew()
    {
        // Arrange
        var (slug, provider) = Provider(StockWatchFileBuilder.Complete(Quarters));

        // Act
        await SyncAsync(provider, _firstSync);

        // Assert
        await using var dbContext = CreateDbContext();
        var company = await dbContext.Companies.Include(x => x.Statements).SingleAsync(x => x.Slug == slug, TestContext.Current.CancellationToken);
        var stock = await dbContext.Instruments.SingleAsync(x => x.CompanyId == company.Id, TestContext.Current.CancellationToken);
        company.FinancialProfile.ShouldBe(FinancialProfile.Standard);
        company.SectorId.ShouldNotBeNull();
        stock.Ticker.Symbol.ShouldBe(slug.ToUpperInvariant());
        company.Statements.Count.ShouldBe(Quarters);
    }

    [Fact]
    public async Task Should_AppendNothing_When_SameDataIsSyncedAgain()
    {
        // Arrange
        var (slug, provider) = Provider(StockWatchFileBuilder.Complete(Quarters));
        await SyncAsync(provider, _firstSync);

        // Act
        await SyncAsync(provider, _secondSync);

        // Assert
        (await StatementsOfAsync(slug)).Count.ShouldBe(Quarters);
    }

    [Fact]
    public async Task Should_AppendCorrectionAsNewVersion_When_ProviderChangesQuarterValues()
    {
        // Arrange
        var (slug, provider) = Provider(StockWatchFileBuilder.Complete(Quarters));
        await SyncAsync(provider, _firstSync);
        var (_, correctedProvider) = Provider(StockWatchFileBuilder.Complete(Quarters).Set(Revenue, 0, "20"), slug);

        // Act
        await SyncAsync(correctedProvider, _secondSync);

        // Assert
        var statements = await StatementsOfAsync(slug);
        statements.Count.ShouldBe(Quarters + 1);
        var firstQuarterVersions = statements.Where(x => x.Period == statements.Min(y => y.Period)).OrderBy(x => x.FetchedAt).Cast<StandardStatement>().ToList();
        firstQuarterVersions.Select(x => x.Revenue).ShouldBe([10, 20]);
    }

    private static (string Slug, FakeFinancialProvider Provider) Provider(StockWatchFileBuilder file, string? slug = null)
    {
        var companySlug = slug ?? UniqueTicker().ToLowerInvariant();
        var details = new CompanyDetailsDto(
            $"Spółka {companySlug}",
            companySlug.ToUpperInvariant(),
            $"PL{companySlug.ToUpperInvariant()}",
            IsBank: false,
            new SectorDto("Przemysł", "Testowy"),
            StockWatchFile.Quarters(file.Build()),
            Warnings: []);
        return (companySlug, new FakeFinancialProvider(new CompanyDto(companySlug, _lastFinancialUpdate), details));
    }

    private async Task SyncAsync(FakeFinancialProvider provider, TimeProvider time)
    {
        await using var dbContext = CreateDbContext(time);
        var handler = new SyncFinancialStatements.Handler(dbContext, provider, time, NullLogger<SyncFinancialStatements.Handler>.Instance);
        await handler.HandleAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<Statement>> StatementsOfAsync(string slug)
    {
        await using var dbContext = CreateDbContext();
        return await dbContext.Statements
            .Where(x => dbContext.Companies.Any(y => y.Slug == slug && y.Id == x.CompanyId))
            .ToListAsync(TestContext.Current.CancellationToken);
    }
}
