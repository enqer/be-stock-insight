using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Aggregates;

public sealed class CompanyStatementsTests
{
    private static readonly DateOnly _monday = new(2026, 10, 19);
    private static readonly DateOnly _tuesday = new(2026, 10, 20);

    private static Company NewCompany() => Company.Create("lpp", FinancialProfile.Standard);

    private static StandardStatement Row(Company company, DateOnly fetchedAt, double revenue, DateOnly? period = null) =>
        TestStatements.Standard(new() { [nameof(StandardStatement.Revenue)] = revenue }, company.Id, period, fetchedAt);

    [Fact]
    public void Should_SkipUnchangedPeriodAndAddNewPeriods_When_BatchIsAdded()
    {
        // Arrange
        var company = NewCompany();
        company.AddStatements([Row(company, _monday, 100)]);

        // Act
        company.AddStatements([
            Row(company, _tuesday, 100),
            Row(company, _tuesday, 101, new DateOnly(2026, 3, 31)),
            Row(company, _tuesday, 100, new DateOnly(2026, 9, 30)),
        ]);

        // Assert
        company.Statements.Skip(1).Select(x => x.Period).ShouldBe([new DateOnly(2026, 3, 31), new DateOnly(2026, 9, 30)]);
    }

    [Fact]
    public void Should_AddCorrection_When_PeriodValuesChange()
    {
        // Arrange
        var company = NewCompany();
        company.AddStatements([Row(company, _monday, 100)]);
        company.AddStatements([
            Row(company, _tuesday, 100),
            Row(company, _tuesday, 101, new DateOnly(2026, 3, 31)),
            Row(company, _tuesday, 100, new DateOnly(2026, 9, 30)),
        ]);

        // Act
        company.AddStatements([Row(company, _tuesday, 120)]);

        // Assert
        company.Statements.Count.ShouldBe(4);
        company.Statements.Last().FetchedAt.ShouldBe(_tuesday);
    }

    [Fact]
    public void Should_RejectBatchWithoutAddingAnything_When_SecondChangeComesOnTheSameDay()
    {
        // Arrange
        var company = NewCompany();
        company.AddStatements([Row(company, _monday, 100)]);

        // Act
        var act = () => company.AddStatements([
            Row(company, _monday, 100, new DateOnly(2026, 3, 31)),
            Row(company, _monday, 150),
        ]);

        // Assert
        Should.Throw<InvalidDataException>(act);
        company.Statements.ShouldHaveSingleItem();
    }

    [Fact]
    public void Should_AddPeriodOnce_When_ItRepeatsUnchangedInOneBatch()
    {
        // Arrange
        var company = NewCompany();

        // Act
        company.AddStatements([Row(company, _monday, 100), Row(company, _monday, 100)]);

        // Assert
        company.Statements.ShouldHaveSingleItem();
    }

    [Fact]
    public void Should_RejectBatch_When_PeriodRepeatsWithDifferentValuesInOneBatch()
    {
        // Arrange
        var company = NewCompany();
        company.AddStatements([Row(company, _monday, 100), Row(company, _monday, 100)]);

        // Act
        var act = () => company.AddStatements([
            Row(company, _tuesday, 100, new DateOnly(2026, 3, 31)),
            Row(company, _tuesday, 101, new DateOnly(2026, 3, 31)),
        ]);

        // Assert
        Should.Throw<InvalidDataException>(act);
        company.Statements.ShouldHaveSingleItem();
    }
}
