using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;

namespace StockInsight.Features.Instruments.Common.Fundamentals;

public static class FundamentalTimeline
{
    private const int QuartersPerYear = 4;
    private const int MonthsPerQuarter = 3;

    public static IReadOnlyList<Statement> NewestVersionPerPeriod(IEnumerable<Statement> statements) =>
        [.. statements.GroupBy(x => x.Period).Select(x => x.MaxBy(y => y.FetchedAt)!)];

    public static IReadOnlyList<KnownFundamentals> ByPublicationDay(IReadOnlyList<Statement> statements)
    {
        var sharesByPeriod = SplitAdjustedSharesByPeriod(statements);
        var knownReports = new List<Statement>();
        var fundamentalsByPublicationDay = new List<KnownFundamentals>();
        foreach (var reportsOfOneDay in statements.GroupBy(PublicationDay).OrderBy(x => x.Key))
        {
            knownReports.AddRange(reportsOfOneDay);
            var knownByPeriod = knownReports.OrderBy(x => x.Period).ToList();
            var latestReport = knownByPeriod[^1];
            var lastEightQuarters = LastConsecutiveQuarters(knownByPeriod, 2 * QuartersPerYear);
            fundamentalsByPublicationDay.Add(new KnownFundamentals(
                reportsOfOneDay.Key,
                latestReport,
                sharesByPeriod[latestReport.Period],
                LastConsecutiveQuarters(knownByPeriod, QuartersPerYear),
                lastEightQuarters?.Take(QuartersPerYear).ToList()));
        }

        return fundamentalsByPublicationDay;
    }

    private static Dictionary<DateOnly, double?> SplitAdjustedSharesByPeriod(IReadOnlyList<Statement> statements)
    {
        var byPeriod = statements.OrderBy(x => x.Period).ToList();
        if (byPeriod.Any(x => x is not StandardStatement))
        {
            return byPeriod.ToDictionary(x => x.Period, x => x.Shares);
        }

        var history = ShareSplits.Normalise([.. byPeriod.Cast<StandardStatement>().Select(Quarter.From)]);
        return byPeriod
            .Select((x, i) => (x.Period, Shares: history.Bases[i] == ShareBase.Ambiguous ? null : history.AdjustedShares[i]))
            .ToDictionary(x => x.Period, x => x.Shares);
    }

    private static DateOnly PublicationDay(Statement statement) => statement.PublishedAt ?? statement.Period;

    private static IReadOnlyList<Statement>? LastConsecutiveQuarters(IReadOnlyList<Statement> knownByPeriod, int count)
    {
        if (knownByPeriod.Count < count)
        {
            return null;
        }

        var last = knownByPeriod.TakeLast(count).ToList();
        var consecutive = last.Zip(last.Skip(1)).All(x => MonthsSinceYearZero(x.Second.Period) - MonthsSinceYearZero(x.First.Period) == MonthsPerQuarter);
        return consecutive ? last : null;
    }

    private static int MonthsSinceYearZero(DateOnly date) => date.Year * 12 + date.Month;
}
