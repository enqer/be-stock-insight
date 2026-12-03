namespace StockInsight.Tests.Shared;

internal sealed class FixedTime(DateTimeOffset utcNow) : TimeProvider
{
    public FixedTime(DateOnly day)
        : this(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero))
    {
    }

    public override DateTimeOffset GetUtcNow() => utcNow;
}
