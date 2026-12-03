using StockInsight.Domain.Aggregates.DecisionRuns;
using StockInsight.Domain.Aggregates.DecisionRuns.Models;

namespace StockInsight.Domain.Tests.Aggregates;

public sealed class DecisionRunTests
{
    private static readonly Guid _portfolio = Guid.CreateVersion7();
    private static readonly Guid _lpp = Guid.CreateVersion7();
    private static readonly Guid _dnp = Guid.CreateVersion7();
    private static readonly DateOnly _decisionDate = new(2026, 8, 15);
    private static readonly DateOnly _sessionDate = new(2026, 8, 17);
    private static readonly DateOnly _periodEnd = new(2026, 6, 30);

    private static RankingInput Ranked(Guid instrument, double score) => new(instrument, score, score, score, score);

    [Fact]
    public void Should_KeepVerdictsAndNumberRankingInOrder_When_RunIsRecorded()
    {
        // Arrange
        VerdictInput[] verdicts = [new VerdictInput(_lpp, "Passed", _periodEnd), new VerdictInput(_dnp, "RoicNotAboveWacc", _periodEnd)];
        RankingInput[] ranking = [Ranked(_dnp, 0.9), Ranked(_lpp, 0.4)];

        // Act
        var run = DecisionRun.Record(_portfolio, _decisionDate, _sessionDate, verdicts, ranking);

        // Assert
        run.Verdicts.Select(x => (x.InstrumentId, x.Reason)).ShouldBe([(_lpp, "Passed"), (_dnp, "RoicNotAboveWacc")]);
        run.Ranking.Select(x => (x.Position, x.InstrumentId)).ShouldBe([(1, _dnp), (2, _lpp)]);
    }

    [Fact]
    public void Should_RejectRun_When_ExecutionIsBeforeDecision()
    {
        // Arrange
        var executedOn = _decisionDate.AddDays(-1);

        // Act
        var act = () => DecisionRun.Record(_portfolio, _decisionDate, executedOn, [], []);

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Should_RejectRun_When_VerdictsHaveDuplicateInstruments()
    {
        // Arrange
        VerdictInput[] verdicts = [new VerdictInput(_lpp, "Passed", _periodEnd), new VerdictInput(_lpp, "Passed", _periodEnd)];

        // Act
        var act = () => DecisionRun.Record(_portfolio, _decisionDate, _sessionDate, verdicts, []);

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    [Fact]
    public void Should_RejectRun_When_RankingHasDuplicateInstruments()
    {
        // Arrange
        RankingInput[] ranking = [Ranked(_lpp, 1), Ranked(_lpp, 0.5)];

        // Act
        var act = () => DecisionRun.Record(_portfolio, _decisionDate, _sessionDate, [], ranking);

        // Assert
        Should.Throw<ArgumentException>(act);
    }
}
