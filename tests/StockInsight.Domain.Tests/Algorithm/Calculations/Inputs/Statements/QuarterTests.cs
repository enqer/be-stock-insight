using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Inputs.Statements;

public sealed class QuarterTests
{
    [Fact]
    public void Should_TakeEveryFieldFromStatementPropertyOfSameName_When_QuarterIsBuiltFromStatement()
    {
        // Arrange
        var values = TestStatements.ValueFields<StandardStatement>().Select((x, i) => (Field: x, Value: (double?)(i + 1))).ToDictionary(x => x.Field, x => x.Value);
        var statement = TestStatements.Standard(values);

        // Act
        var quarter = Quarter.From(statement);

        // Assert
        quarter.Period.ShouldBe(statement.Period);
        quarter.PublishedAt.ShouldBe(statement.PublishedAt);
        quarter.Label.ShouldBe("Q2 2026");
        foreach (var field in typeof(Quarter).GetProperties().Where(x => x.PropertyType == typeof(double?)))
        {
            field.GetValue(quarter).ShouldBe(typeof(StandardStatement).GetProperty(field.Name)!.GetValue(statement), field.Name);
        }
    }

    [Theory]
    [InlineData(2026, 3, 31, "Q1 2026")]
    [InlineData(2024, 12, 31, "Q4 2024")]
    public void Should_LabelQuarterInSourceNotation_When_PeriodIsQuarterEnd(int year, int month, int day, string label)
    {
        // Arrange
        var quarter = new Quarter { Period = new DateOnly(year, month, day) };

        // Act
        var result = quarter.Label;

        // Assert
        result.ShouldBe(label);
    }
}
