using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Aggregates;

public sealed class StatementContentTests
{
    [Fact]
    public void Should_IncludeEveryStandardFieldInComparison_When_AnyFieldIsCorrected()
    {
        // Arrange
        var fields = TestStatements.ValueFields<StandardStatement>();
        var values = NumberedValues(fields);
        var statement = Create<StandardStatement>(values);

        // Act
        var sameContentForSameValues = statement.HasSameContent(Create<StandardStatement>(values));
        var sameContentAfterCorrection = fields.ToDictionary(x => x, x => statement.HasSameContent(Create<StandardStatement>(Corrected(values, x))));

        // Assert
        fields.Count.ShouldBe(47);
        typeof(StandardStatement).GetProperties().Count(x => x.PropertyType == typeof(double?)).ShouldBe(47);
        sameContentForSameValues.ShouldBeTrue();
        foreach (var (field, sameContent) in sameContentAfterCorrection)
        {
            sameContent.ShouldBeFalse(field);
        }
    }

    [Fact]
    public void Should_IncludeEveryBankFieldInComparison_When_AnyFieldIsCorrected()
    {
        // Arrange
        var fields = TestStatements.ValueFields<BankStatement>();
        var values = NumberedValues(fields);
        var statement = Create<BankStatement>(values);

        // Act
        var sameContentForSameValues = statement.HasSameContent(Create<BankStatement>(values));
        var sameContentAfterCorrection = fields.ToDictionary(x => x, x => statement.HasSameContent(Create<BankStatement>(Corrected(values, x))));

        // Assert
        fields.Count.ShouldBe(27);
        typeof(BankStatement).GetProperties().Count(x => x.PropertyType == typeof(double?)).ShouldBe(27);
        sameContentForSameValues.ShouldBeTrue();
        foreach (var (field, sameContent) in sameContentAfterCorrection)
        {
            sameContent.ShouldBeFalse(field);
        }
    }

    [Fact]
    public void Should_TreatAsDifferentContent_When_ValueIsMissingInOneAndZeroInOther()
    {
        // Arrange
        var missing = TestStatements.Standard();
        var zero = TestStatements.Standard(new() { [nameof(StandardStatement.Revenue)] = 0 });

        // Act
        var sameContent = missing.HasSameContent(zero);

        // Assert
        sameContent.ShouldBeFalse();
    }

    [Fact]
    public void Should_TreatAsSameContent_When_OnlyFetchDateDiffers()
    {
        // Arrange
        var statement = TestStatements.Standard();
        var fetchedLater = TestStatements.Standard(fetchedAt: new DateOnly(2026, 10, 2));

        // Act
        var sameContent = statement.HasSameContent(fetchedLater);

        // Assert
        sameContent.ShouldBeTrue();
    }

    [Fact]
    public void Should_TreatAsDifferentContent_When_PublicationDateDiffers()
    {
        // Arrange
        var statement = TestStatements.Standard();
        var publishedOnOtherDate = TestStatements.Create<StandardStatement>(null, null, null, null, new DateOnly(2026, 8, 21));

        // Act
        var sameContent = statement.HasSameContent(publishedOnOtherDate);

        // Assert
        sameContent.ShouldBeFalse();
    }

    [Fact]
    public void Should_TreatAsDifferentContent_When_StatementKindDiffers()
    {
        // Arrange
        var statement = TestStatements.Standard();
        var bankStatement = TestStatements.Bank();

        // Act
        var sameContent = statement.HasSameContent(bankStatement);

        // Assert
        sameContent.ShouldBeFalse();
    }

    private static Dictionary<string, double?> NumberedValues(IReadOnlyCollection<string> fields) =>
        fields.Select((x, i) => (Field: x, Value: (double?)(i + 1))).ToDictionary(x => x.Field, x => x.Value);

    private static Dictionary<string, double?> Corrected(Dictionary<string, double?> values, string field) =>
        new(values) { [field] = values[field] + 0.5 };

    private static TStatement Create<TStatement>(Dictionary<string, double?> values)
        where TStatement : Statement =>
        TestStatements.Create<TStatement>(values, null, null, null, TestStatements.PublishedAt);
}
