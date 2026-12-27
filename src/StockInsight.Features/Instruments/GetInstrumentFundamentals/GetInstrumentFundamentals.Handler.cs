using StockInsight.Domain.ValueObjects;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.GetInstrumentFundamentals.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetInstrumentFundamentals;

public static partial class GetInstrumentFundamentals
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
            var timeline = FundamentalTimeline.ByPublicationDay(FundamentalTimeline.NewestVersionPerPeriod(statements));
            var measures = FundamentalSnapshot.At(timeline, stock.PriceDate, stock.Close);

            return new Response(
                stock.PriceDate,
                measures.MarketCap,
                measures.PriceToEarnings,
                measures.PriceToBook,
                measures.DividendYield,
                measures.ReturnOnEquity,
                measures.LatestReport?.Period);
        }
    }
}
