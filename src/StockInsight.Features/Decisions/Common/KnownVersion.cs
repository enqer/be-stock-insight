namespace StockInsight.Features.Decisions.Common;

internal static class KnownVersion
{
    public static T Of<T>(IEnumerable<T> versions, Func<T, DateOnly> fetchedAt, DateOnly? knownOn)
        where T : class
    {
        if (knownOn is not { } day)
        {
            return versions.MaxBy(fetchedAt)!;
        }

        var newestFetchedByThatDay = versions.Where(x => fetchedAt(x) <= day).MaxBy(fetchedAt);
        var firstFetched = versions.MinBy(fetchedAt)!;
        return newestFetchedByThatDay ?? firstFetched;
    }
}
