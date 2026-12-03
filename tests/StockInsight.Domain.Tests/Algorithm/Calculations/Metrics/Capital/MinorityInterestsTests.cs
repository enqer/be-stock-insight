using StockInsight.Domain.Algorithm.Calculations.Metrics.Capital;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Capital;

public sealed class MinorityInterestsTests
{
    [Fact]
    public void Should_TreatMinoritiesAsInsideEquity_When_BalanceClosesWithoutThem()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.TotalAssets, [200]), (x => x.Equity, [100]), (x => x.MinorityInterests, [10]), (x => x.NonCurrentLiabilities, [50]), (x => x.CurrentLiabilities, [50])]);

        // Act
        var insideEquity = MinorityInterests.AreInsideEquity(sheet);
        var minorities = MinorityInterests.At(sheet, 0, insideEquity: true);

        // Assert
        insideEquity.ShouldBeTrue();
        minorities.ShouldBe(0);
    }

    [Fact]
    public void Should_TreatMinoritiesAsOutsideEquity_When_BalanceClosesOnlyWithThem()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.TotalAssets, [210]), (x => x.Equity, [100]), (x => x.MinorityInterests, [10]), (x => x.NonCurrentLiabilities, [50]), (x => x.CurrentLiabilities, [50])]);

        // Act
        var insideEquity = MinorityInterests.AreInsideEquity(sheet);
        var minorities = MinorityInterests.At(sheet, 0, insideEquity: false);

        // Assert
        insideEquity.ShouldBeFalse();
        minorities.ShouldBe(10);
    }
}
