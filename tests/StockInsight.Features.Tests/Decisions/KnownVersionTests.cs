using StockInsight.Features.Decisions.Common;

namespace StockInsight.Features.Tests.Decisions;

public sealed class KnownVersionTests
{
    private static readonly Version[] _versions =
    [
        new(new DateOnly(2026, 8, 20), "pierwsza"),
        new(new DateOnly(2026, 10, 2), "korekta"),
    ];

    private static string Known(DateOnly? on) => KnownVersion.Of(_versions, x => x.FetchedAt, on).Value;

    [Fact]
    public void Should_UseNewestVersion_When_ThereIsNoDecisionDate()
    {
        // Act
        var known = Known(null);

        // Assert
        known.ShouldBe("korekta");
    }

    [Fact]
    public void Should_NotUseCorrection_When_CorrectionWasFetchedAfterDecisionDate()
    {
        // Act
        var known = Known(new DateOnly(2026, 9, 15));

        // Assert
        known.ShouldBe("pierwsza");
    }

    [Fact]
    public void Should_UseVersion_When_VersionWasFetchedUpToDecisionDate()
    {
        // Act
        var known = Known(new DateOnly(2026, 10, 2));

        // Assert
        known.ShouldBe("korekta");
    }

    [Fact]
    public void Should_StandInWithFirstVersion_When_NothingWasFetchedBeforeDecisionDate()
    {
        // Act
        var known = Known(new DateOnly(2020, 2, 15));

        // Assert
        known.ShouldBe("pierwsza");
    }

    private sealed record Version(DateOnly FetchedAt, string Value);
}
