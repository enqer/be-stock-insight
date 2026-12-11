using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentValuation;

public static partial class GetInstrumentValuation
{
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
            var newestVersionPerPeriod = FundamentalTimeline.NewestVersionPerPeriod(statements);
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
        var fundamentalsByPublicationDay = FundamentalTimeline.ByPublicationDay(statements);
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

            points.Add(new ValuationPoint(date, FundamentalFormulas.MultipleValue(multiple, close, knownFundamentals)));
        }

        return points;
    }
}
