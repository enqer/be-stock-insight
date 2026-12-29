using StockInsight.Domain.Algorithm.Decisions;
using StockInsight.Domain.Algorithm.Strategy.Ranking;
using StockInsight.Domain.Algorithm.Strategy.Ranking.Models;

namespace StockInsight.Domain.Tests.Algorithm.Strategy;

public sealed class QualityRankingTests
{
    private static RankingCandidate Candidate(string ticker, double headroom, double? roiic = 0.2, double? conversion = 1.0) =>
        new(ticker, new QualityComponents(headroom, roiic, conversion, 3));

    [Theory]
    [InlineData(2.0, 0.2)]
    [InlineData(4.0, 0.8)]
    [InlineData(1.0, 0.0)]
    public void Should_CountStrictlySmallerValuesIncludingCandidateItself_When_CalculatingPercentile(double value, double expectedPercentile)
    {
        // Arrange
        double[] distribution = [1, 2, 2, 3, 4];

        // Act
        var percentile = QualityRanking.Percentile(value, distribution);

        // Assert
        percentile.ShouldBe(expectedPercentile);
    }

    [Fact]
    public void Should_ReturnNeutralPercentile_When_ComponentIsMissing()
    {
        // Arrange
        double[] distribution = [1.0, 2, 3, 4, 5];

        // Act
        var percentile = QualityRanking.Percentile(null, distribution);

        // Assert
        percentile.ShouldBe(0.5);
    }

    [Fact]
    public void Should_ReturnNeutralPercentile_When_FewerThanFiveValues()
    {
        // Arrange
        double[] distribution = [1.0, 2, 3, 4];

        // Act
        var percentile = QualityRanking.Percentile(3, distribution);

        // Assert
        percentile.ShouldBe(0.5);
    }

    [Fact]
    public void Should_ScoreAsEqualWeightMeanOfThreePercentiles_When_OneComponentIsMissing()
    {
        // Arrange
        RankingCandidate[] candidates =
        [
            Candidate("A", 0.1, 0.1, 0.1), Candidate("B", 0.2, 0.2, 0.2), Candidate("C", 0.3, 0.3, 0.3),
            Candidate("D", 0.4, 0.4, 0.4), Candidate("E", 0.5, 0.5, null), Candidate("F", 0.05, 0.05, 0.05),
        ];

        // Act
        var ranked = QualityRanking.Rank(candidates).ToDictionary(x => x.Ticker);

        // Assert
        ranked["D"].Score.ShouldBe((4.0 / 6 + 4.0 / 6 + 4.0 / 5) / 3);
        ranked["E"].CashConversionPercentile.ShouldBe(0.5);
        ranked["E"].Score.ShouldBe((5.0 / 6 + 5.0 / 6 + 0.5) / 3);
    }

    [Fact]
    public void Should_KeepUniverseOrder_When_ScoresTie()
    {
        // Arrange
        var tickersInUniverseOrder = Enumerable.Range(0, 40).Select(i => $"T{(i * 17) % 40:00}").ToList();
        RankingCandidate[] candidates = [.. tickersInUniverseOrder.Select(x => Candidate(x, 0.3))];

        // Act
        var ranked = QualityRanking.Rank(candidates);

        // Assert
        ranked.Select(x => x.Ticker).ShouldBe(tickersInUniverseOrder);
    }
}
