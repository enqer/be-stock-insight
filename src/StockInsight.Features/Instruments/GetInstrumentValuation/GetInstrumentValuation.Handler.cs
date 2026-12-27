using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;
using StockInsight.Features.Instruments.Common.Prices;
using StockInsight.Features.Instruments.GetInstrumentValuation.Models;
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

    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<Response> HandleAsync(string ticker, ValuationMultiple? multiple, CancellationToken cancellationToken)
        {
            if (await sql.QuerySingleOrDefaultAsync<StockRow>(StockRow.Sql, new { Ticker = new Ticker(ticker).Symbol }, cancellationToken) is not { } stock)
            {
                return new Response(Multiple: null, AvailableMultiples: [], Points: []);
            }

            var availableMultiples = AvailableMultiples(stock.FinancialProfile);
            var selectedMultiple = multiple ?? availableMultiples[0];
            if (!availableMultiples.Contains(selectedMultiple))
            {
                return new Response(selectedMultiple, availableMultiples, Points: []);
            }

            var statements = await PublishedStatements.OfCompanyAsync(sql, stock.CompanyId, stock.FinancialProfile, cancellationToken);
            var newestVersionPerPeriod = FundamentalTimeline.NewestVersionPerPeriod(statements);
            var closesOldestFirst = await sql.QueryAsync<CloseRow>(CloseRow.Sql, new { stock.InstrumentId }, cancellationToken);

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
