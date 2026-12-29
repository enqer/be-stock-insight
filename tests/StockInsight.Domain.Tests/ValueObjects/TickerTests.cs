using StockInsight.Domain.ValueObjects;

namespace StockInsight.Domain.Tests.ValueObjects;

public sealed class TickerTests
{
    [Fact]
    public void Should_NormalizeSymbolToUpperCaseWithoutWhitespace_When_SymbolHasLowerCaseAndSpaces()
    {
        // Act
        var ticker = new Ticker("  cdr ");

        // Assert
        ticker.Symbol.ShouldBe("CDR");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_RejectSymbol_When_ItIsEmpty(string symbol)
    {
        // Act
        var act = () => new Ticker(symbol);

        // Assert
        Should.Throw<ArgumentException>(act);
    }
}
