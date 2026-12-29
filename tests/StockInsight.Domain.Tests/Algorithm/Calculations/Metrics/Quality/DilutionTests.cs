using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality.Enums;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Quality;

public sealed class DilutionTests
{
    [Fact]
    public void Should_ComputeYearOverYearDilutionFromShareCount_When_BothCountsAreOnUnifiedBase()
    {
        // Act
        var result = Dilution.YearOverYear(110, ShareBase.Unified, 100, ShareBase.Unified);

        // Assert
        result!.Value.ShouldBe(0.10, 1e-12);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Should_ReturnMissing_When_ShareBaseIsAmbiguousOnEitherSide(bool now, bool before)
    {
        // Arrange
        var baseNow = now ? ShareBase.Ambiguous : ShareBase.Unified;
        var baseBefore = before ? ShareBase.Ambiguous : ShareBase.Unified;

        // Act
        var result = Dilution.YearOverYear(800, baseNow, 100, baseBefore);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void Should_ReturnMissingNotZero_When_CurrentShareCountIsMissing()
    {
        // Act
        var result = Dilution.YearOverYear(null, ShareBase.Unified, 100, ShareBase.Unified);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void Should_ReturnMissingNotZero_When_YearAgoShareCountIsZero()
    {
        // Act
        var result = Dilution.YearOverYear(110, ShareBase.Unified, 0, ShareBase.Unified);

        // Assert
        result.ShouldBeNull();
    }
}
