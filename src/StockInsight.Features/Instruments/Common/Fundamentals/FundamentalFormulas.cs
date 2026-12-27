using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;

namespace StockInsight.Features.Instruments.Common.Fundamentals;

public static class FundamentalFormulas
{
    private const double ZlotyPerStatementUnit = 1000;
    private const double Percent = 100;

    public static double? MarketCap(double close, KnownFundamentals known) =>
        known.SplitAdjustedShares is { } shares && shares > 0 ? close * shares : null;

    public static double? MultipleValue(ValuationMultiple multiple, double close, KnownFundamentals known)
    {
        if (MarketCap(close, known) is not { } marketCap)
        {
            return null;
        }

        return multiple switch
        {
            ValuationMultiple.PriceToEarnings => Ratio(marketCap, LastFourQuartersSum(known, x => x.NetProfit)),
            ValuationMultiple.PriceToBook => Ratio(marketCap, known.LatestReport.Equity),
            ValuationMultiple.PriceToSales => Ratio(marketCap, LastFourQuartersSum(known, Revenue)),
            ValuationMultiple.EnterpriseValueToEbitda => Ratio(EnterpriseValue(marketCap, known.LatestReport), LastFourQuartersSum(known, x => (x as StandardStatement)?.Ebitda)),
            ValuationMultiple.EnterpriseValueToEbit => Ratio(EnterpriseValue(marketCap, known.LatestReport), LastFourQuartersSum(known, x => (x as StandardStatement)?.Ebit)),
            ValuationMultiple.EnterpriseValueToSales => Ratio(EnterpriseValue(marketCap, known.LatestReport), LastFourQuartersSum(known, Revenue)),
            ValuationMultiple.PriceToOperatingCashFlow => Ratio(marketCap, LastFourQuartersSum(known, x => x.OperatingCashFlow)),
            ValuationMultiple.DividendYield => DividendYieldPercent(marketCap, LastFourQuartersSum(known, x => x.Dividends)),
            _ => throw new ArgumentOutOfRangeException(nameof(multiple), multiple, "unknown valuation multiple"),
        };
    }

    public static double? ReturnOnEquityPercent(KnownFundamentals known) =>
        PercentOfPositive(LastFourQuartersSum(known, x => x.NetProfit), known.LatestReport.Equity);

    public static double? NetMarginPercent(KnownFundamentals known) =>
        PercentOfPositive(LastFourQuartersSum(known, x => x.NetProfit), LastFourQuartersSum(known, Revenue));

    public static double? RevenueGrowthPercent(KnownFundamentals known) =>
        GrowthPercent(LastFourQuartersSum(known, Revenue), Sum(known.PreviousFourQuarters, Revenue));

    public static double? NetProfitGrowthPercent(KnownFundamentals known) =>
        GrowthPercent(LastFourQuartersSum(known, x => x.NetProfit), Sum(known.PreviousFourQuarters, x => x.NetProfit));

    public static ProfitBridge? ProfitBridgeOf(KnownFundamentals known)
    {
        if (Sum(known.LastFourQuarters, Revenue) is not { } revenue || revenue <= 0
            || Sum(known.PreviousFourQuarters, Revenue) is not { } previousRevenue || previousRevenue <= 0
            || Sum(known.LastFourQuarters, ProfitOnSales) is not { } profitOnSales
            || Sum(known.PreviousFourQuarters, ProfitOnSales) is not { } previousProfitOnSales
            || Sum(known.LastFourQuarters, Ebit) is not { } ebit
            || Sum(known.PreviousFourQuarters, Ebit) is not { } previousEbit
            || Sum(known.LastFourQuarters, x => x.NetProfit) is not { } netProfit
            || Sum(known.PreviousFourQuarters, x => x.NetProfit) is not { } previousNetProfit
            || Sum(known.LastFourQuarters, DiscontinuedOperationsOrZero) is not { } discontinued
            || Sum(known.PreviousFourQuarters, DiscontinuedOperationsOrZero) is not { } previousDiscontinued)
        {
            return null;
        }

        var (basis, marginProfit, previousMarginProfit) =
            Sum(known.LastFourQuarters, GrossProfitOnSales) is { } grossProfit
            && Sum(known.PreviousFourQuarters, GrossProfitOnSales) is { } previousGrossProfit
                ? (MarginBasis.GrossProfitOnSales, grossProfit, previousGrossProfit)
                : (MarginBasis.ProfitOnSales, profitOnSales, previousProfitOnSales);
        var margin = marginProfit / revenue;
        var previousMargin = previousMarginProfit / previousRevenue;
        var isMarginSplit = margin > 0 && previousMargin > 0;

        List<BridgeFactor> factors = isMarginSplit
            ?
            [
                new(BridgeFactorKind.Revenue, (revenue - previousRevenue) * (margin + previousMargin) / 2),
                new(BridgeFactorKind.Margin, (margin - previousMargin) * (revenue + previousRevenue) / 2),
            ]
            : [new(BridgeFactorKind.MarginProfit, marginProfit - previousMarginProfit)];
        if (basis == MarginBasis.GrossProfitOnSales)
        {
            factors.Add(new(BridgeFactorKind.SellingAndAdministrativeCosts, (profitOnSales - marginProfit) - (previousProfitOnSales - previousMarginProfit)));
        }

        factors.Add(new(BridgeFactorKind.OtherOperating, (ebit - profitOnSales) - (previousEbit - previousProfitOnSales)));
        factors.Add(new(BridgeFactorKind.FinanceAndTax, (netProfit - discontinued - ebit) - (previousNetProfit - previousDiscontinued - previousEbit)));
        if (discontinued != 0 || previousDiscontinued != 0)
        {
            factors.Add(new(BridgeFactorKind.DiscontinuedOperations, discontinued - previousDiscontinued));
        }

        return new ProfitBridge(
            known.LatestReport.Period,
            basis,
            previousNetProfit,
            netProfit,
            previousRevenue,
            revenue,
            previousMargin,
            margin,
            factors);
    }

    private static double? Revenue(Statement statement) => (statement as StandardStatement)?.Revenue;

    private static double? Ebit(Statement statement) => (statement as StandardStatement)?.Ebit;

    private static double? ProfitOnSales(Statement statement) => (statement as StandardStatement)?.ProfitOnSales;

    private static double? GrossProfitOnSales(Statement statement) => (statement as StandardStatement)?.GrossProfitOnSales;

    private static double? DiscontinuedOperationsOrZero(Statement statement) => statement.DiscontinuedOperations ?? 0.0;

    private static double? Ratio(double? valueInZloty, double? denominatorInStatementUnits)
    {
        if (valueInZloty is not { } value || value <= 0 || denominatorInStatementUnits is not { } denominator || denominator <= 0)
        {
            return null;
        }

        return value / (denominator * ZlotyPerStatementUnit);
    }

    private static double? DividendYieldPercent(double marketCap, double? dividendsInStatementUnits)
    {
        if (dividendsInStatementUnits is not { } dividends)
        {
            return null;
        }

        var paidOutInZloty = Math.Abs(dividends) * ZlotyPerStatementUnit;
        return paidOutInZloty / marketCap * Percent;
    }

    private static double? PercentOfPositive(double? numerator, double? positiveDenominator) =>
        numerator is { } value && positiveDenominator is { } denominator && denominator > 0 ? value / denominator * Percent : null;

    private static double? GrowthPercent(double? current, double? previous) =>
        current is { } now && previous is { } before && before > 0 ? (now - before) / before * Percent : null;

    private static double? EnterpriseValue(double marketCap, Statement latest)
    {
        if (latest is not StandardStatement standard || standard.Cash is not { } cash)
        {
            return null;
        }

        var debtParts = new[]
        {
            standard.LongTermBorrowings,
            standard.ShortTermBorrowings,
            standard.LongTermLeaseLiabilities,
            standard.ShortTermLeaseLiabilities,
            standard.LongTermBonds,
            standard.ShortTermBonds,
        }.OfType<double>().ToList();
        if (debtParts.Count == 0)
        {
            return null;
        }

        var netDebtInZloty = (debtParts.Sum() - cash) * ZlotyPerStatementUnit;
        return marketCap + netDebtInZloty;
    }

    private static double? LastFourQuartersSum(KnownFundamentals known, Func<Statement, double?> item) => Sum(known.LastFourQuarters, item);

    private static double? Sum(IReadOnlyList<Statement>? quarters, Func<Statement, double?> item)
    {
        if (quarters is null)
        {
            return null;
        }

        var values = quarters.Select(item).ToList();
        return values.Any(x => x is null) ? null : values.Sum(x => x!.Value);
    }
}
