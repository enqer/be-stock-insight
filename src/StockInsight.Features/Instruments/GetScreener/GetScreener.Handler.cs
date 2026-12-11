using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Instruments.Common.Fundamentals;
using StockInsight.Features.Instruments.Common.Fundamentals.Enums;
using StockInsight.Features.Instruments.Common.Fundamentals.Models;
using StockInsight.Features.Instruments.GetScreener.Models;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Instruments.GetScreener;

public static partial class GetScreener
{
    internal sealed class Handler(AppDbContext dbContext, ISqlRepository sql) : IHandler
    {
        public async Task<IReadOnlyList<Response>> HandleAsync(CancellationToken cancellationToken)
        {
            var stocks = await sql.QueryAsync<ScreenerStockRow>(ScreenerStockRow.Sql, new { InstrumentKind = InstrumentKind.Stock }, cancellationToken);
            var statements = await dbContext.Statements.AsNoTracking()
                .Where(x => x.PublishedAt == null || x.PublishedAt <= x.FetchedAt)
                .ToListAsync(cancellationToken);
            var timelineByCompany = statements
                .GroupBy(x => x.CompanyId)
                .ToDictionary(x => x.Key, x => FundamentalTimeline.ByPublicationDay(FundamentalTimeline.NewestVersionPerPeriod(x)));

            return [.. stocks.Select(x => RowOf(x, timelineByCompany.GetValueOrDefault(x.CompanyId) ?? []))];
        }

        private static Response RowOf(ScreenerStockRow stock, IReadOnlyList<KnownFundamentals> timeline)
        {
            var known = timeline.LastOrDefault(x => stock.PriceDate is not { } priceDate || x.PublicationDay <= priceDate);
            double? Multiple(ValuationMultiple multiple) =>
                known is not null && stock.Close is { } close ? FundamentalFormulas.MultipleValue(multiple, close, known) : null;

            return new Response(
                stock.Ticker,
                stock.Name,
                stock.MacroSector,
                stock.Sector,
                stock.Close,
                known is not null && stock.Close is { } lastClose ? FundamentalFormulas.MarketCap(lastClose, known) : null,
                Multiple(ValuationMultiple.PriceToEarnings),
                Multiple(ValuationMultiple.PriceToBook),
                Multiple(ValuationMultiple.PriceToSales),
                Multiple(ValuationMultiple.EnterpriseValueToEbitda),
                Multiple(ValuationMultiple.DividendYield),
                known is null ? null : FundamentalFormulas.ReturnOnEquityPercent(known),
                known is null ? null : FundamentalFormulas.NetMarginPercent(known),
                known is null ? null : FundamentalFormulas.RevenueGrowthPercent(known),
                known is null ? null : FundamentalFormulas.NetProfitGrowthPercent(known));
        }
    }
}
