using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality.Enums;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.Quality;

public sealed class ShareSplitsTests
{
    [Fact]
    public void Should_TreatAsSplit_When_BonusIssueHasProportionalShareCapital()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Shares, [100, 800]), (x => x.ShareCapital, [10, 80]), (x => x.ShareIssue, [0, 0])]);

        // Act
        var history = ShareSplits.Normalise(sheet);

        // Assert
        history.AdjustedShares.ShouldBe(new double?[] { 800, 800 });
        history.Bases.ShouldAllBe(x => x == ShareBase.Unified);
    }

    [Fact]
    public void Should_MarkBaseAmbiguousNotGuessed_When_IntegerMultipleHasCapitalInAnotherProportion()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Shares, [100, 100, 600]), (x => x.ShareCapital, [10, 10, 30.4]), (x => x.ShareIssue, [0, 0, 0])]);

        // Act
        var history = ShareSplits.Normalise(sheet);

        // Assert
        history.Bases.ShouldBe([ShareBase.Ambiguous, ShareBase.Ambiguous, ShareBase.Unified]);
    }

    [Fact]
    public void Should_NotTreatAsSplit_When_RightsIssueBringsCash()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Shares, [100, 200]), (x => x.ShareCapital, [10, 20]), (x => x.ShareIssue, [0, 1800])]);

        // Act
        var history = ShareSplits.Normalise(sheet);

        // Assert
        history.AdjustedShares.ShouldBe(new double?[] { 100, 200 });
    }

    [Fact]
    public void Should_BeMissingAndNotRescaleEarlierHistory_When_ShareCountIsZero()
    {
        // Arrange
        var sheet = TestQuarters.With([(x => x.Shares, [100, 0, 100]), (x => x.ShareIssue, [0, 0, 0])]);

        // Act
        var history = ShareSplits.Normalise(sheet);

        // Assert
        history.AdjustedShares.ShouldBe(new double?[] { 100, null, 100 });
        history.Bases.ShouldAllBe(x => x == ShareBase.Unified);
    }
}
