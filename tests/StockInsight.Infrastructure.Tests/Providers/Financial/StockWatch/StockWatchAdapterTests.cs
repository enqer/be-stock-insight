using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Infrastructure.Providers.Financial.StockWatch;
using StockInsight.Tests.Shared;

namespace StockInsight.Infrastructure.Tests.Providers.Financial.StockWatch;

public sealed class StockWatchAdapterTests
{
    private static readonly Company _standardCompany = Company.Create("test", FinancialProfile.Standard);
    private static readonly Company _bank = Company.Create("bank", FinancialProfile.Bank);
    private static readonly DateOnly _fetchedAt = new(2026, 10, 1);

    [Fact]
    public void Should_FillEveryStoredColumnInEveryQuarter_When_FileIsComplete()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete();
        var columns = typeof(StandardStatement).GetProperties().Where(x => x.PropertyType == typeof(double?)).ToList();

        // Act
        var statements = Statements(file);

        // Assert
        statements.Count.ShouldBe(20);
        columns.Count.ShouldBe(47);
        statements.ShouldAllBe(x => columns.All(y => y.GetValue(x) != null));
        statements.ShouldAllBe(x => x.CompanyId == _standardCompany.Id && x.FetchedAt == _fetchedAt);
    }

    [Fact]
    public void Should_TakePeriodsFromFirstDataRowAsQuarterEndsInFileOrder_When_FileHasManyPeriods()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete(periods: 21);

        // Act
        var statements = Statements(file);

        // Assert
        statements[0].Period.ShouldBe(new DateOnly(2015, 3, 31));
        statements[^1].Period.ShouldBe(new DateOnly(2020, 3, 31));
        statements.Select(x => x.Period).ShouldBe(statements.Select(x => x.Period).Order());
    }

    [Theory]
    [InlineData("H1 2015")]
    [InlineData("Q5 2015")]
    [InlineData("2015 Q1")]
    [InlineData("Q1 99999")]
    public void Should_RejectPeriod_When_PeriodIsNotQuarter(string period)
    {
        // Arrange
        var text = StockWatchFileBuilder.Complete().Build().Replace("Q1 2015", period, StringComparison.Ordinal);

        // Act
        var act = () => Statements(text);

        // Assert
        Should.Throw<InvalidDataException>(act);
    }

    [Fact]
    public void Should_StoreNothing_When_CompanyHasNoPublishedQuarters()
    {
        // Act
        var statements = StockWatchAdapter.ToStatements(_standardCompany, [], _fetchedAt);

        // Assert
        statements.ShouldBeEmpty();
    }

    [Fact]
    public void Should_StoreNothing_When_FileHasNoPublishedQuarters()
    {
        // Act
        var statements = Statements("brak danych\n");

        // Assert
        statements.ShouldBeEmpty();
    }

    [Fact]
    public void Should_MapToStandardStatements_When_ProfileIsStandard()
    {
        // Arrange
        var quarters = StockWatchFile.Quarters(StockWatchFileBuilder.Complete().Build());

        // Act
        var statements = StockWatchAdapter.ToStatements(_standardCompany, quarters, _fetchedAt);

        // Assert
        statements.ShouldAllBe(x => x is StandardStatement);
    }

    [Fact]
    public void Should_RejectFile_When_FileIsOfOtherFamilyThanProfile()
    {
        // Arrange
        var quarters = StockWatchFile.Quarters(StockWatchFileBuilder.Complete().Build());

        // Act
        var act = () => StockWatchAdapter.ToStatements(_bank, quarters, _fetchedAt);

        // Assert
        Should.Throw<MissingLabelException>(act);
    }

    [Fact]
    public void Should_StoreNothing_When_BankHasNoPublishedQuarters()
    {
        // Act
        var statements = StockWatchAdapter.ToStatements(_bank, [], _fetchedAt);

        // Assert
        statements.ShouldBeEmpty();
    }

    [Fact]
    public void Should_RejectFileNamingTheRow_When_RevenueRowIsMissing()
    {
        // Arrange
        var text = StockWatchFileBuilder.Complete().Remove("Przychody").Build();

        // Act
        var act = () => Statements(text);

        // Assert
        var missing = Should.Throw<MissingLabelException>(act);
        missing.Message.ShouldBe("missing row 'Przychody'");
    }

    [Fact]
    public void Should_RejectFile_When_PublicationDateRowIsMissing()
    {
        // Arrange
        var text = StockWatchFileBuilder.Complete().Remove(StockWatchFileBuilder.PublicationDate).Build();

        // Act
        var act = () => Statements(text);

        // Assert
        Should.Throw<MissingLabelException>(act).Message.ShouldBe($"missing row '{StockWatchFileBuilder.PublicationDate}'");
    }

    [Fact]
    public void Should_NotTakeLabelFromLongTermSection_When_LabelIsMissingFromShortTermSection()
    {
        // Arrange
        var text = StockWatchFileBuilder.Complete().Remove("Kredyty i pożyczki", 1).Build();

        // Act
        var act = () => Statements(text);

        // Assert
        var missing = Should.Throw<MissingLabelException>(act);
        missing.Message.ShouldContain("Zobowiązania krótkoterminowe");
    }

    [Fact]
    public void Should_NotTakeLabelFromShortTermSection_When_LabelIsMissingFromLongTermSection()
    {
        // Arrange
        var text = StockWatchFileBuilder.Complete().Remove("Kredyty i pożyczki", 0).Build();

        // Act
        var act = () => Statements(text);

        // Assert
        Should.Throw<MissingLabelException>(act).Message.ShouldContain("Zobowiązania długoterminowe");
    }

    [Fact]
    public void Should_RejectFileRatherThanReadCrosswise_When_BalanceSectionsAreSwapped()
    {
        // Arrange
        var swapped = StockWatchFileBuilder.Complete().Build()
            .Replace("Zobowiązania długoterminowe", "#", StringComparison.Ordinal)
            .Replace("Zobowiązania krótkoterminowe", "Zobowiązania długoterminowe", StringComparison.Ordinal)
            .Replace("#", "Zobowiązania krótkoterminowe", StringComparison.Ordinal);

        // Act
        var act = () => Statements(swapped);

        // Assert
        Should.Throw<MissingLabelException>(act).Message.ShouldContain("'Kredyty i pożyczki'");
    }

    [Fact]
    public void Should_ReadSameLabelFromItsOwnBalanceSection_When_LabelRepeatsInTwoSections()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete()
            .Set("Kredyty i pożyczki", 0, "100")
            .Set("Kredyty i pożyczki", 1, "7");

        // Act
        var first = Statements(file)[0];

        // Assert
        first.LongTermBorrowings.ShouldBe(100);
        first.ShortTermBorrowings.ShouldBe(7);
    }

    [Fact]
    public void Should_StoreZeroInTotalAsMissingButKeepZeroElsewhere_When_SourceShowsZero()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete()
            .Set("Przychody", 0, "0")
            .Set("Kapitał własny", 0, "0")
            .Set("Zysk operacyjny", 0, "0");

        // Act
        var first = Statements(file)[0];

        // Assert
        first.Revenue.ShouldBeNull();
        first.Equity.ShouldBeNull();
        first.Ebit.ShouldBe(0);
    }

    [Fact]
    public void Should_RebuildTotalAssetsFromAssets_When_TotalAssetsRowIsMissing()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete()
            .Remove(StockWatchFileBuilder.TotalAssets)
            .Set("Aktywa trwałe", 0, "30")
            .Set("Aktywa obrotowe", 0, "12");

        // Act
        var statements = Statements(file);

        // Assert
        statements[0].TotalAssets.ShouldBe(42);
    }

    [Fact]
    public void Should_RebuildTotalAssetsFromAssets_When_TotalAssetsHaveGaps()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete().Set(StockWatchFileBuilder.TotalAssets, 0, "", "-");

        // Act
        var statements = Statements(file);

        // Assert
        statements.Take(3).Select(x => x.TotalAssets).ShouldBe(new double?[] { 20, 20, 10 });
    }

    [Fact]
    public void Should_RebuildTotalAssetsFromRawAssetsBeforeZeroRuleLikePython_When_TotalAssetsAreEmpty()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete()
            .Set(StockWatchFileBuilder.TotalAssets, 0, "")
            .Set("Aktywa trwałe", 0, "0")
            .Set("Aktywa obrotowe", 0, "5");

        // Act
        var first = Statements(file)[0];

        // Assert
        first.TotalAssets.ShouldBe(5);
        first.NonCurrentAssets.ShouldBeNull();
    }

    [Fact]
    public void Should_StoreTotalAssetsAsMissingWithoutRebuild_When_SourceTotalAssetsAreZero()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete().Set(StockWatchFileBuilder.TotalAssets, 0, "0");

        // Act
        var first = Statements(file)[0];

        // Assert
        first.TotalAssets.ShouldBeNull();
    }

    [Fact]
    public void Should_KeepTotalAssetsMissing_When_NeitherSourceRowNorAssetsHaveValues()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete()
            .Set(StockWatchFileBuilder.TotalAssets, 0, "")
            .Set("Aktywa trwałe", 0, "")
            .Set("Aktywa obrotowe", 0, "");

        // Act
        var first = Statements(file)[0];

        // Assert
        first.TotalAssets.ShouldBeNull();
    }

    [Fact]
    public void Should_ParsePublicationDatesAndLeaveUnreadableOnesMissing_When_SomeDatesAreEmptyOrInvalid()
    {
        // Arrange
        var file = StockWatchFileBuilder.Complete()
            .Set(StockWatchFileBuilder.PublicationDate, 0, " 15.05.2015", "", "nie-data");

        // Act
        var statements = Statements(file);

        // Assert
        statements[0].PublishedAt.ShouldBe(new DateOnly(2015, 5, 15));
        statements[1].PublishedAt.ShouldBeNull();
        statements[2].PublishedAt.ShouldBeNull();
        statements[3].PublishedAt.ShouldBe(new DateOnly(2016, 2, 15));
    }

    private static IReadOnlyList<StandardStatement> Statements(string text) =>
        [.. StockWatchAdapter.ToStatements(_standardCompany, StockWatchFile.Quarters(text), _fetchedAt).Cast<StandardStatement>()];

    private static IReadOnlyList<StandardStatement> Statements(StockWatchFileBuilder file) => Statements(file.Build());
}
