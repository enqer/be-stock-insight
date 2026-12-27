namespace StockInsight.Features.Instruments.GetInstrumentTrend.Models;

public sealed record PriceTrendMeasures(
    DateOnly AsOf,
    double? TrendRatio,
    double? ReturnTwelveMonthsSkippingLastMonth,
    double? ReturnLastMonth,
    double ShareOfYearHigh);
