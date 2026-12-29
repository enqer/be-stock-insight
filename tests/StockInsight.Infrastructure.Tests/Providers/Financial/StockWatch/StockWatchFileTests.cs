using StockInsight.Tests.Shared;

namespace StockInsight.Infrastructure.Tests.Providers.Financial.StockWatch;

public sealed class StockWatchFileTests
{
    [Fact]
    public void Should_ReadOnlyRowsWithMoreThanEightFields_When_FileHasShorterRows()
    {
        // Arrange
        var eightFields = Line("Krótki", 7);
        var nineFields = Line("Długi", 8);

        // Act
        var rows = StockWatchFile.Rows(eightFields + "\n" + nineFields);

        // Assert
        rows.Select(x => x.Label).ShouldBe(["Długi"]);
        rows[0].Cells.Count.ShouldBe(8);
    }

    [Fact]
    public void Should_JoinWrappedLabelWithNextDataRow_When_LabelWrapsToNextLine()
    {
        // Arrange
        var text = "Zobowiązania\n" + Line("długoterminowe", 20);

        // Act
        var rows = StockWatchFile.Rows(text);

        // Assert
        rows.Single().Label.ShouldBe("Zobowiązania długoterminowe");
    }

    [Fact]
    public void Should_NotTreatLineAsWrappedLabel_When_LineContainsDigit()
    {
        // Arrange
        var text = "Zysk 2020\n" + Line("netto", 20);

        // Act
        var rows = StockWatchFile.Rows(text);

        // Assert
        rows.Single().Label.ShouldBe("netto");
    }

    [Fact]
    public void Should_KeepRepeatedLabelsInOrderOfAppearance_When_LabelRepeats()
    {
        // Arrange
        var text = Line("Kredyty i pożyczki", 20, "1") + "\n" + Line("Kredyty i pożyczki", 20, "2");

        // Act
        var rows = StockWatchFile.Rows(text);

        // Assert
        rows.Select(x => x.Cells[0]).ShouldBe(["1", "2"]);
    }

    [Fact]
    public void Should_NotLeakLineEndingIntoLastCell_When_LinesEndWithWindowsLineEndings()
    {
        // Arrange
        var text = Line("Dane / Okres", 20, "Q1 2020") + "\r\n" + Line("Przychody", 20) + "\r\n";

        // Act
        var rows = StockWatchFile.Rows(text);

        // Assert
        rows[0].Cells[^1].ShouldBe("Q1 2020");
        rows.Count.ShouldBe(2);
    }

    private static string Line(string label, int cells, string value = "1") =>
        label + "\t" + string.Join("\t", Enumerable.Repeat(value, cells));
}
