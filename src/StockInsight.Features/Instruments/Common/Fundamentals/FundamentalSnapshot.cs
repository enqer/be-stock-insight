using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;

namespace StockInsight.Features.Instruments.Common.Fundamentals;

public static class FundamentalSnapshot
{
    public static KeyMeasures At(IReadOnlyList<KnownFundamentals> timeline, DateOnly? priceDate, double? close)
    {
        var known = timeline.LastOrDefault(x => priceDate is not { } day || x.PublicationDay <= day);
        if (known is null)
        {
            return KeyMeasures.None;
        }

        double? Multiple(ValuationMultiple multiple) =>
            close is { } knownClose ? FundamentalFormulas.MultipleValue(multiple, knownClose, known) : null;

        return new KeyMeasures(
            known.LatestReport,
            close is { } lastClose ? FundamentalFormulas.MarketCap(lastClose, known) : null,
            Multiple(ValuationMultiple.PriceToEarnings),
            Multiple(ValuationMultiple.PriceToBook),
            Multiple(ValuationMultiple.PriceToSales),
            Multiple(ValuationMultiple.EnterpriseValueToEbitda),
            Multiple(ValuationMultiple.DividendYield),
            FundamentalFormulas.ReturnOnEquityPercent(known),
            FundamentalFormulas.NetMarginPercent(known),
            FundamentalFormulas.RevenueGrowthPercent(known),
            FundamentalFormulas.NetProfitGrowthPercent(known));
    }
}
