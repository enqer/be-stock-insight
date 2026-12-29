using System.Globalization;
using StockInsight.Infrastructure.Providers.Financial.StockWatch;

namespace StockInsight.Infrastructure.Tests.Providers.Financial.StockWatch;

public sealed class StockWatchNumberTests
{
    [Theory]
    [InlineData("1 703 500", 1703500d)]
    [InlineData("-13 424", -13424d)]
    [InlineData("1\u00A0234,5", 1234.5d)]
    [InlineData("\u22125", -5d)]
    [InlineData("  42  ", 42d)]
    [InlineData("0", 0d)]
    public void Should_ParseNumbers_When_WrittenInSourceFormat(string raw, double expected)
    {
        // Act
        var number = StockWatchNumber.Parse(raw);

        // Assert
        number.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-")]
    [InlineData("abonament")]
    [InlineData("dostępne w Abonamencie")]
    [InlineData("n/d")]
    public void Should_ReturnMissingRatherThanZero_When_CellIsMissingOrUnreadable(string? raw)
    {
        // Act
        var number = StockWatchNumber.Parse(raw);

        // Assert
        number.ShouldBeNull();
    }

    [Fact]
    public void Should_ParseSameNumbers_When_ThreadCultureIsPolish()
    {
        // Arrange
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("pl-PL");

            // Act
            var decimalComma = StockWatchNumber.Parse("1,5");
            var decimalPoint = StockWatchNumber.Parse("1.5");
            var thousandsSpaceAndDecimalComma = StockWatchNumber.Parse("2 000,25");

            // Assert
            decimalComma.ShouldBe(1.5);
            decimalPoint.ShouldBe(1.5);
            thousandsSpaceAndDecimalComma.ShouldBe(2000.25);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
