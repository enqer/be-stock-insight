using StockInsight.Infrastructure.Providers.Financial.Models;

namespace StockInsight.Tests.Shared;

internal static class StockWatchFile
{
    private const int MinDataFields = 8;
    private const int MaxWrappedLabelLength = 60;

    public static IReadOnlyList<StatementDto> Quarters(string text)
    {
        var rows = Rows(text);
        return rows.Count == 0
            ? []
            : [.. rows[0].Cells.Select((x, i) => new StatementDto(
                x,
                [.. rows.Skip(1).Select(y => new StatementCellDto(y.Label, i < y.Cells.Count ? y.Cells[i] : null))]))];
    }

    public static IReadOnlyList<StockWatchRow> Rows(string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var rows = new List<StockWatchRow>();
        var pendingLabel = string.Empty;

        foreach (var fields in lines.Select(x => x.Split('\t')))
        {
            if (fields.Length > MinDataFields)
            {
                var label = pendingLabel.Length > 0
                    ? (pendingLabel + " " + fields[0]).Trim()
                    : fields[0].Trim();
                rows.Add(new StockWatchRow(label, [.. fields.Skip(1)]));
                pendingLabel = string.Empty;
                continue;
            }

            if (fields.Length == 1
                && fields[0].Trim() is { Length: > 0 and < MaxWrappedLabelLength } wrapped
                && !wrapped.Any(char.IsDigit))
            {
                pendingLabel = wrapped;
            }
        }

        return rows;
    }
}
