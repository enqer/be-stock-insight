using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.GetInstrumentProfitBridge.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentProfitBridge;

public static partial class GetInstrumentProfitBridge
{
    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<Response?> HandleAsync(string ticker, CancellationToken cancellationToken)
        {
            if (await sql.QuerySingleOrDefaultAsync<StockRow>(StockRow.Sql, new { Ticker = new Ticker(ticker).Symbol }, cancellationToken) is not { } stock)
            {
                return null;
            }

            var statements = await PublishedStatements.OfCompanyAsync(sql, stock.CompanyId, stock.FinancialProfile, cancellationToken);
            var latestKnown = FundamentalTimeline.ByPublicationDay(FundamentalTimeline.NewestVersionPerPeriod(statements)).LastOrDefault();
            return new Response(latestKnown is null ? null : FundamentalFormulas.ProfitBridgeOf(latestKnown));
        }
    }
}
