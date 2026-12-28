using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Models;

namespace StockInsight.Features.Portfolios.GetModelPortfolio;

public static class ModelPortfolioHistory
{
    private const double IndexBase = 100;

    public static IReadOnlyDictionary<Guid, DateOnly> OpenedOn(Portfolio portfolio)
    {
        var openedOn = new Dictionary<Guid, DateOnly>();
        foreach (var day in portfolio.Transactions.Select(x => x.Date).Distinct().Order())
        {
            var held = portfolio.HoldingsOn(day).Positions;
            foreach (var closed in openedOn.Keys.Where(x => !held.ContainsKey(x)).ToList())
            {
                openedOn.Remove(closed);
            }

            foreach (var opened in held.Keys.Where(x => !openedOn.ContainsKey(x)))
            {
                openedOn[opened] = day;
            }
        }

        return openedOn;
    }

    public static IReadOnlyList<GetModelPortfolio.CurvePoint> Curve(
        Portfolio portfolio,
        IReadOnlyDictionary<Guid, IReadOnlyList<(DateOnly Date, double Close)>> closesByInstrument,
        IReadOnlyList<(DateOnly Date, double Close)> benchmarkCloses)
    {
        var holdingsChangedOn = portfolio.Transactions.Select(x => x.Date).Distinct().ToDictionary(x => x, portfolio.HoldingsOn);
        var closesOn = closesByInstrument.SelectMany(x => x.Value.Select(y => (Instrument: x.Key, y.Date, y.Close))).ToLookup(x => x.Date);
        var benchmarkOn = benchmarkCloses.ToDictionary(x => x.Date, x => x.Close);
        var latestClose = new Dictionary<Guid, double>();
        PortfolioHoldings? holdings = null;
        double? portfolioBase = null;
        double? benchmarkBase = null;
        var points = new List<GetModelPortfolio.CurvePoint>();
        foreach (var day in closesOn.Select(x => x.Key).Concat(benchmarkOn.Keys).Concat(holdingsChangedOn.Keys).Distinct().Order())
        {
            if (holdingsChangedOn.TryGetValue(day, out var changed))
            {
                holdings = changed;
            }

            foreach (var close in closesOn[day])
            {
                latestClose[close.Instrument] = close.Close;
            }

            if (!benchmarkOn.TryGetValue(day, out var benchmark) || holdings is null || ValueOf(holdings, latestClose) is not { } value)
            {
                continue;
            }

            portfolioBase ??= value;
            benchmarkBase ??= benchmark;
            points.Add(new GetModelPortfolio.CurvePoint(day, value / portfolioBase.Value * IndexBase, benchmark / benchmarkBase.Value * IndexBase));
        }

        return points;
    }

    private static double? ValueOf(PortfolioHoldings holdings, IReadOnlyDictionary<Guid, double> latestClose)
    {
        var value = (double)holdings.Cash;
        foreach (var (instrument, quantity) in holdings.Positions)
        {
            if (!latestClose.TryGetValue(instrument, out var close))
            {
                return null;
            }

            value += (double)quantity * close;
        }

        return value;
    }
}
