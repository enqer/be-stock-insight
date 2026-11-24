using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality;
using StockInsight.Domain.Algorithm.Calculations.Metrics.Quality.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.GetInstrumentValuation.Enums;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentValuation;

public static partial class GetInstrumentValuation
{
    private const double ZlotyPerStatementUnit = 1000;
    private const int QuartersPerYear = 4;
    private const int MonthsPerQuarter = 3;

    private static readonly IReadOnlyList<ValuationMultiple> _standardMultiples =
    [
        ValuationMultiple.PriceToEarnings,
        ValuationMultiple.PriceToBook,
        ValuationMultiple.PriceToSales,
        ValuationMultiple.EnterpriseValueToEbitda,
        ValuationMultiple.EnterpriseValueToEbit,
        ValuationMultiple.EnterpriseValueToSales,
        ValuationMultiple.PriceToOperatingCashFlow,
        ValuationMultiple.DividendYield,
    ];

    private static readonly IReadOnlyList<ValuationMultiple> _bankMultiples =
    [
        ValuationMultiple.PriceToEarnings,
        ValuationMultiple.PriceToBook,
        ValuationMultiple.DividendYield,
    ];

    internal sealed class Handler(AppDbContext dbContext) : IHandler
    {
        public async Task<Response> HandleAsync(string ticker, ValuationMultiple? multiple, CancellationToken cancellationToken)
        {
            var symbol = new Ticker(ticker);
            var stock = await dbContext.Instruments.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Ticker == symbol && x.CompanyId != null, cancellationToken);
            if (stock is null)
            {
                return new Response(Multiple: null, AvailableMultiples: [], Points: []);
            }

            var profile = await dbContext.Companies.AsNoTracking()
                .Where(x => x.Id == stock.CompanyId)
                .Select(x => x.FinancialProfile)
                .SingleAsync(cancellationToken);
            var availableMultiples = AvailableMultiples(profile);
            var selectedMultiple = multiple ?? availableMultiples[0];
            if (!availableMultiples.Contains(selectedMultiple))
            {
                return new Response(selectedMultiple, availableMultiples, Points: []);
            }

            var statements = await dbContext.Statements.AsNoTracking()
                .Where(x => x.CompanyId == stock.CompanyId)
                .Where(x => x.PublishedAt == null || x.PublishedAt <= x.FetchedAt)
                .ToListAsync(cancellationToken);
            var newestVersionPerPeriod = statements.GroupBy(x => x.Period).Select(x => x.MaxBy(y => y.FetchedAt)!).ToList();
            var closesOldestFirst = await dbContext.DailyPrices.AsNoTracking()
                .Where(x => x.InstrumentId == stock.Id)
                .OrderBy(x => x.Date)
                .Select(x => new { x.Date, x.Close })
                .ToListAsync(cancellationToken);

            var points = DailyValues(selectedMultiple, newestVersionPerPeriod, [.. closesOldestFirst.Select(x => (x.Date, x.Close))]);
            return new Response(selectedMultiple, availableMultiples, points);
        }
    }

    private static IReadOnlyList<ValuationMultiple> AvailableMultiples(FinancialProfile profile) =>
        profile == FinancialProfile.Bank ? _bankMultiples : _standardMultiples;

    private static IReadOnlyList<ValuationPoint> DailyValues(
        ValuationMultiple multiple, IReadOnlyList<Statement> statements, IReadOnlyList<(DateOnly Date, double Close)> closesOldestFirst)
    {
        var fundamentalsByPublicationDay = FundamentalsByPublicationDay(statements, SplitAdjustedSharesByPeriod(statements));
        var points = new List<ValuationPoint>(closesOldestFirst.Count);
        var nextFundamentalsIndex = 0;
        KnownFundamentals? knownFundamentals = null;
        foreach (var (date, close) in closesOldestFirst)
        {
            while (nextFundamentalsIndex < fundamentalsByPublicationDay.Count && fundamentalsByPublicationDay[nextFundamentalsIndex].PublicationDay <= date)
            {
                knownFundamentals = fundamentalsByPublicationDay[nextFundamentalsIndex];
                nextFundamentalsIndex++;
            }

            if (knownFundamentals is null)
            {
                continue;
            }

            points.Add(new ValuationPoint(date, MultipleValue(multiple, close, knownFundamentals)));
        }

        return points;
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

    private static List<KnownFundamentals> FundamentalsByPublicationDay(IReadOnlyList<Statement> statements, IReadOnlyDictionary<DateOnly, double?> sharesByPeriod)
    {
        var knownReports = new List<Statement>();
        var fundamentalsByPublicationDay = new List<KnownFundamentals>();
        foreach (var reportsOfOneDay in statements.GroupBy(PublicationDay).OrderBy(x => x.Key))
        {
            knownReports.AddRange(reportsOfOneDay);
            var knownByPeriod = knownReports.OrderBy(x => x.Period).ToList();
            var latestReport = knownByPeriod[^1];
            fundamentalsByPublicationDay.Add(new KnownFundamentals(
                reportsOfOneDay.Key, latestReport, sharesByPeriod[latestReport.Period], LastFourConsecutiveQuarters(knownByPeriod)));
        }

        return fundamentalsByPublicationDay;
    }

    private static DateOnly PublicationDay(Statement statement) => statement.PublishedAt ?? statement.Period;

    private static IReadOnlyList<Statement>? LastFourConsecutiveQuarters(IReadOnlyList<Statement> knownByPeriod)
    {
        if (knownByPeriod.Count < QuartersPerYear)
        {
            return null;
        }

        var lastFour = knownByPeriod.TakeLast(QuartersPerYear).ToList();
        var consecutive = lastFour.Zip(lastFour.Skip(1)).All(x => MonthsSinceYearZero(x.Second.Period) - MonthsSinceYearZero(x.First.Period) == MonthsPerQuarter);
        return consecutive ? lastFour : null;
    }

    private static int MonthsSinceYearZero(DateOnly date) => date.Year * 12 + date.Month;

    private static double? MultipleValue(ValuationMultiple multiple, double close, KnownFundamentals knownFundamentals)
    {
        if (knownFundamentals.SplitAdjustedShares is not { } shares || shares <= 0)
        {
            return null;
        }

        var marketCap = close * shares;
        return multiple switch
        {
            ValuationMultiple.PriceToEarnings => Ratio(marketCap, LastFourQuartersSum(knownFundamentals, x => x.NetProfit)),
            ValuationMultiple.PriceToBook => Ratio(marketCap, knownFundamentals.LatestReport.Equity),
            ValuationMultiple.PriceToSales => Ratio(marketCap, LastFourQuartersSum(knownFundamentals, x => (x as StandardStatement)?.Revenue)),
            ValuationMultiple.EnterpriseValueToEbitda => Ratio(EnterpriseValue(marketCap, knownFundamentals.LatestReport), LastFourQuartersSum(knownFundamentals, x => (x as StandardStatement)?.Ebitda)),
            ValuationMultiple.EnterpriseValueToEbit => Ratio(EnterpriseValue(marketCap, knownFundamentals.LatestReport), LastFourQuartersSum(knownFundamentals, x => (x as StandardStatement)?.Ebit)),
            ValuationMultiple.EnterpriseValueToSales => Ratio(EnterpriseValue(marketCap, knownFundamentals.LatestReport), LastFourQuartersSum(knownFundamentals, x => (x as StandardStatement)?.Revenue)),
            ValuationMultiple.PriceToOperatingCashFlow => Ratio(marketCap, LastFourQuartersSum(knownFundamentals, x => x.OperatingCashFlow)),
            ValuationMultiple.DividendYield => DividendYieldPercent(marketCap, LastFourQuartersSum(knownFundamentals, x => x.Dividends)),
            _ => throw new ArgumentOutOfRangeException(nameof(multiple), multiple, "unknown valuation multiple"),
        };
    }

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
        return paidOutInZloty / marketCap * 100;
    }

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

    private static double? LastFourQuartersSum(KnownFundamentals knownFundamentals, Func<Statement, double?> item)
    {
        if (knownFundamentals.LastFourQuarters is not { } quarters)
        {
            return null;
        }

        var values = quarters.Select(item).ToList();
        return values.Any(x => x is null) ? null : values.Sum(x => x!.Value);
    }

    private sealed record KnownFundamentals(DateOnly PublicationDay, Statement LatestReport, double? SplitAdjustedShares, IReadOnlyList<Statement>? LastFourQuarters);
}
