using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;
using StockInsight.Features.Instruments.GetScreener.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetScreener;

public static partial class GetScreener
{
    internal sealed class Handler(ISqlRepository sql) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var stocks = await sql.QueryAsync<ScreenerStockRow>(ScreenerStockRow.Sql, new { InstrumentKind = InstrumentKind.Stock }, cancellationToken);
            var statements = await PublishedStatements.OfAllCompaniesAsync(sql, cancellationToken);
            var timelineByCompany = statements
                .GroupBy(x => x.CompanyId)
                .ToDictionary(x => x.Key, x => FundamentalTimeline.ByPublicationDay(FundamentalTimeline.NewestVersionPerPeriod(x)));

            return [.. stocks.Select(x => RowOf(x, timelineByCompany.GetValueOrDefault(x.CompanyId) ?? []))];
        }

        private static Response RowOf(ScreenerStockRow stock, IReadOnlyList<KnownFundamentals> timeline)
        {
            var measures = FundamentalSnapshot.At(timeline, stock.PriceDate, stock.Close);
            return new Response(
                stock.Ticker,
                stock.Name,
                stock.MacroSector,
                stock.Sector,
                stock.Close,
                measures.MarketCap,
                measures.PriceToEarnings,
                measures.PriceToBook,
                measures.PriceToSales,
                measures.EnterpriseValueToEbitda,
                measures.DividendYield,
                measures.ReturnOnEquity,
                measures.NetMargin,
                measures.RevenueGrowth,
                measures.NetProfitGrowth);
        }
    }
}
