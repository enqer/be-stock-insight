using StockInsight.Domain.Algorithm.Strategy;

namespace StockInsight.Domain.Algorithm.Backtest;

public static class BacktestCalendar
{
    private static readonly DateOnly _productionStart = new(2012, 2, 15);
    private static readonly DateOnly _productionEnd = new(2026, 8, 15);

    public static DateOnly EarliestStart => _productionStart;

    public static DateOnly ProductionEnd => _productionEnd;

    public static IReadOnlyList<DateOnly> Production() => QuarterlyUpTo(_productionEnd);

    public static IReadOnlyList<DateOnly> Monthly(DateOnly start, DateOnly end) => DecisionCalendar.Monthly(start, end);

    public static IReadOnlyList<DateOnly> QuarterlyUpTo(DateOnly lastDay) => DecisionCalendar.Quarterly(_productionStart, lastDay);
}
