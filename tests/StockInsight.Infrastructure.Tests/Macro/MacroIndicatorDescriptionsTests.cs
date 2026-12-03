using StockInsight.Domain.Aggregates.Macro.Enums;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Macro.Models;

namespace StockInsight.Infrastructure.Tests.Macro;

public sealed class MacroIndicatorDescriptionsTests
{
    [Fact]
    public void Should_HaveUniqueUppercaseCountryAndCode_When_DescriptionsAreLoaded()
    {
        // Act
        var descriptions = MacroIndicatorDescriptions.Load();

        // Assert
        descriptions.Select(x => (x.Country, x.Code)).Distinct().Count().ShouldBe(descriptions.Count);
        descriptions.ShouldAllBe(x => x.Country == x.Country.ToUpperInvariant() && x.Code == x.Code.ToUpperInvariant());
    }

    [Fact]
    public void Should_ParseKnownValues_When_DescriptionsAreLoaded()
    {
        // Act
        var descriptions = MacroIndicatorDescriptions.Load();

        // Assert
        descriptions.Single(x => x.Code == "INRT").ShouldBe(new MacroIndicatorDescription("PL", "INRT", "Stopa referencyjna NBP", MacroIndicatorKind.Rate, MacroUnit.Percent));
    }

    [Fact]
    public void Should_KeepEmptyColumnsMissing_When_DescriptionsAreLoaded()
    {
        // Act
        var descriptions = MacroIndicatorDescriptions.Load();

        // Assert
        descriptions.Single(x => x.Code == "FNRS").Unit.ShouldBeNull();
    }
}
