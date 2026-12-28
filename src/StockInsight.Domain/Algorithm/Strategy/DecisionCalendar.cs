namespace StockInsight.Domain.Algorithm.Strategy;

public static class DecisionCalendar
{
    private static readonly int[] _months = [2, 5, 8, 11];

    public static IReadOnlyList<DateOnly> Quarterly(DateOnly from, DateOnly to) =>
        [.. Enumerable.Range(from.Year, Math.Max(0, to.Year - from.Year + 1))
            .SelectMany(x => _months.Select(y => new DateOnly(x, y, 15)))
            .Where(x => x >= from && x <= to)];

    public static IReadOnlyList<DateOnly> Monthly(DateOnly start, DateOnly to) =>
        [.. Enumerable.Range(0, Math.Max(0, (to.Year - start.Year) * 12 + to.Month - start.Month + 1))
            .Select(start.AddMonths)
            .Where(x => x <= to)];

    public static DateOnly MonthlyAfter(DateOnly start, DateOnly day) => Monthly(start, day.AddMonths(2)).First(x => x > day);
}
