using StockInsight.Features.Instruments.GetInstrumentTrend.Models;

namespace StockInsight.Features.Instruments.GetInstrumentTrend;

public static class PriceTrend
{
    public const int MovingAverageSessions = 200;
    public const int YearHighSessions = 250;
    public const int SkippedDays = 30;
    public const int MomentumDays = 365;
    public const int MaxReferenceAgeDays = 10;

    public static PriceTrendMeasures? Of(IReadOnlyList<(DateOnly Date, double Close)> closesOldestFirst)
    {
        if (closesOldestFirst.Count == 0)
        {
            return null;
        }

        var (asOf, close) = closesOldestFirst[^1];
        var monthAgo = ReferenceClose(closesOldestFirst, asOf.AddDays(-SkippedDays));
        var yearAgo = ReferenceClose(closesOldestFirst, asOf.AddDays(-MomentumDays));
        double? movingAverage = closesOldestFirst.Count >= MovingAverageSessions
            ? closesOldestFirst.TakeLast(MovingAverageSessions).Average(x => x.Close)
            : null;
        var yearHigh = closesOldestFirst.TakeLast(YearHighSessions).Max(x => x.Close);

        return new PriceTrendMeasures(
            asOf,
            TrendRatio: close / movingAverage,
            ReturnTwelveMonthsSkippingLastMonth: monthAgo / yearAgo - 1,
            ReturnLastMonth: close / monthAgo - 1,
            ShareOfYearHigh: close / yearHigh);
    }

    private static double? ReferenceClose(IReadOnlyList<(DateOnly Date, double Close)> closesOldestFirst, DateOnly day) =>
        closesOldestFirst
            .Where(x => x.Date <= day && x.Date >= day.AddDays(-MaxReferenceAgeDays))
            .Select(x => (double?)x.Close)
            .LastOrDefault();
}
