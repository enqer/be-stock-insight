using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Macro.Enums;
using StockInsight.IntegrationTests.Infrastructure;
using StockInsight.Tests.Shared;

namespace StockInsight.IntegrationTests.Macro;

public sealed class MacroIndicatorsImportTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Country = "QE";
    private const string DescribedCountry = "PL";
    private const string DescribedCode = "CPIY";
    private static readonly DateOnly _january = new(2026, 1, 30);
    private static readonly DateOnly _february = new(2026, 2, 27);
    private static readonly FixedTime _monday = new(new DateOnly(2026, 11, 2));
    private static readonly FixedTime _tuesday = new(new DateOnly(2026, 11, 3));

    private Task<int> Import(TimeProvider time, string country, string code, double februaryValue) =>
        ImportMacroAsync(time, country, code, [(_january, 1.5), (_february, februaryValue)]);

    [Fact]
    public async Task Should_NotAppendUnchangedValuesAndAppendCorrectionAsNewRow_When_SeriesIsImportedAgain()
    {
        // Act
        var firstImportCount = await Import(_monday, Country, "SAME", -0.4);
        var unchangedImportCount = await Import(_monday, Country, "SAME", -0.4);
        var correctionImportCount = await Import(_tuesday, Country, "SAME", -0.3);

        // Assert
        await using var dbContext = CreateDbContext();
        var indicator = await dbContext.MacroIndicators.SingleAsync(x => x.Country == Country && x.Code == "SAME", TestContext.Current.CancellationToken);
        var february = await dbContext.MacroIndicatorValues
            .Where(x => x.IndicatorId == indicator.Id && x.Period == _february)
            .OrderBy(x => x.FetchedAt)
            .Select(x => new { x.FetchedAt, x.Value })
            .ToListAsync(TestContext.Current.CancellationToken);
        firstImportCount.ShouldBe(2);
        unchangedImportCount.ShouldBe(0);
        correctionImportCount.ShouldBe(1);
        february.Select(x => (x.FetchedAt, x.Value)).ShouldBe([(new DateOnly(2026, 11, 2), -0.4), (new DateOnly(2026, 11, 3), -0.3)]);
    }

    [Fact]
    public async Task Should_RejectSecondCorrection_When_MadeOnTheSameDay()
    {
        // Arrange
        await Import(_monday, Country, "TWICE", 2.0);

        // Act
        var act = () => Import(_monday, Country, "TWICE", 2.1);

        // Assert
        await Should.ThrowAsync<InvalidDataException>(act);
    }

    [Fact]
    public async Task Should_ApplyDescriptionsFromFileAndLeaveUnknownCodesUndescribed_When_ImportingDescribedAndUnknownCodes()
    {
        // Arrange
        var undescribedCode = UniqueCode("N");

        // Act
        await Import(_monday, DescribedCountry, DescribedCode, 3.75);
        await Import(_monday, DescribedCountry, undescribedCode, 1.0);

        // Assert
        await using var dbContext = CreateDbContext();
        var described = await dbContext.MacroIndicators.SingleAsync(x => x.Country == DescribedCountry && x.Code == DescribedCode, TestContext.Current.CancellationToken);
        var undescribed = await dbContext.MacroIndicators.SingleAsync(x => x.Country == DescribedCountry && x.Code == undescribedCode, TestContext.Current.CancellationToken);
        described.Name.ShouldBe("Inflacja CPI r/r");
        described.Kind.ShouldBe(MacroIndicatorKind.Inflation);
        described.Unit.ShouldBe(MacroUnit.Percent);
        undescribed.Name.ShouldBeNull();
    }
}
