using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.GetInstrumentStatements.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentStatements;

public static partial class GetInstrumentStatements
{
    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<IReadOnlyList<Response>?> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            if (await sql.QuerySingleOrDefaultAsync<StockRow>(StockRow.Sql, new { Ticker = new Ticker(ticker).Symbol }, cancellationToken) is not { } stock)
            {
                return null;
            }

            var statements = await PublishedStatements.OfCompanyAsync(sql, stock.CompanyId, stock.FinancialProfile, cancellationToken);
            return [.. FundamentalTimeline.NewestVersionPerPeriod(statements).OrderByDescending(x => x.Period).Select(ToResponse)];
        }
    }

    internal static Response ToResponse(Statement statement)
    {
        var filledItems = statement.GetType().GetProperties()
            .Where(x => x.PropertyType == typeof(double?))
            .Select(x => (x.Name, Value: (double?)x.GetValue(statement)))
            .Where(x => x.Value is not null)
            .ToDictionary(x => x.Name, x => x.Value!.Value);
        return new Response(statement.Period, statement.PublishedAt, filledItems);
    }
}
