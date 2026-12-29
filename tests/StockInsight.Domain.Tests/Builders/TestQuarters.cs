using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;

namespace StockInsight.Domain.Tests.Builders;

internal static class TestQuarters
{
    private const int DaysPerQuarter = 91;

    public static IReadOnlyList<Quarter> With(
        (Expression<Func<Quarter, double?>> Field, double?[] Values)[] series,
        string[]? periodLabels = null,
        string[]? publicationDates = null)
    {
        var count = series.Length > 0 ? series[0].Values.Length : periodLabels?.Length ?? publicationDates?.Length ?? 0;
        var labels = periodLabels ?? [.. Enumerable.Range(0, count).Select(QuarterLabel)];
        var quarters = labels
            .Select((x, i) => new Quarter { Period = QuarterEnd(x), PublishedAt = ParseDate(publicationDates?[i]) })
            .ToArray();

        foreach (var (field, values) in series)
        {
            var property = (PropertyInfo)((MemberExpression)field.Body).Member;
            for (var i = 0; i < quarters.Length; i++)
            {
                property.SetValue(quarters[i], values[i]);
            }
        }

        return quarters;
    }

    public static string QuarterLabel(int index) =>
        string.Create(CultureInfo.InvariantCulture, $"Q{index % 4 + 1} {2000 + index / 4}");

    public static string[] Dates(int count, DateOnly from) =>
        [.. Enumerable.Range(0, count).Select(x => Date(from.AddDays(x * DaysPerQuarter)))];

    public static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public static double?[] Repeat(double? value, int count) => [.. Enumerable.Repeat(value, count)];

    public static DateOnly QuarterEnd(string label)
    {
        var month = int.Parse(label[1..2], CultureInfo.InvariantCulture) * 3;
        var year = int.Parse(label[3..], CultureInfo.InvariantCulture);
        return new DateOnly(year, month, DateTime.DaysInMonth(year, month));
    }

    private static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParseExact(text?.Trim(), "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
