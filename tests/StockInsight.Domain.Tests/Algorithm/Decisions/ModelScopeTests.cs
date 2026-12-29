using StockInsight.Domain.Algorithm.Decisions.Scope;

namespace StockInsight.Domain.Tests.Algorithm.Decisions;

public sealed class ModelScopeTests
{
    [Fact]
    public void Should_ExcludeExactlyThe29CapitalIntermediariesOfWykluczeniaPy_When_ScopeIsLoaded()
    {
        // Act
        var count = ModelScope.Exclusions.Count;

        // Assert
        count.ShouldBe(29);
    }

    [Theory]
    [InlineData("PZU")]
    [InlineData("KRU")]
    [InlineData("XTB")]
    [InlineData("06N")]
    public void Should_PutOutOfScope_When_CompanyIsCapitalIntermediary(string ticker)
    {
        // Act
        var excluded = ModelScope.Exclusions.ContainsKey(ticker);

        // Assert
        excluded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("PKO")]
    [InlineData("GPW")]
    [InlineData("LPP")]
    public void Should_KeepInScope_When_CompanyIsBankExchangeOperatorOrOrdinaryCompany(string ticker)
    {
        // Act
        var excluded = ModelScope.Exclusions.ContainsKey(ticker);

        // Assert
        excluded.ShouldBeFalse();
    }
}
