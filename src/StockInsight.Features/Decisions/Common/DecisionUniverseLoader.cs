using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Instruments.Enums;
using StockInsight.Domain.Aggregates.Macro.Enums;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market.Models;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Statements.Models;
using StockInsight.Domain.Algorithm.Decisions.Pipeline;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.ValueObjects;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.Features.Decisions.Common;

internal sealed class DecisionUniverseLoader(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<AcceptedCompany>> LoadAsync(
        string riskFreeRateCode, IReadOnlySet<string>? onlyTickers, DateOnly? knownOn, CancellationToken cancellationToken) =>
        [.. (await EvaluateAsync(riskFreeRateCode, onlyTickers, knownOn, cancellationToken)).OfType<AcceptedCompany>()];

    public async Task<IReadOnlyList<CompanyOutcome>> EvaluateAsync(
        string riskFreeRateCode, IReadOnlySet<string>? onlyTickers, DateOnly? knownOn, CancellationToken cancellationToken)
    {
        var indexPrices = await ReadBetaIndexPricesAsync(cancellationToken);
        var riskFreeRate = await ReadRiskFreeRateAsync(riskFreeRateCode, knownOn, cancellationToken);

        var stockByCompanyId = await dbContext.Instruments.AsNoTracking()
            .Where(x => x.Kind == InstrumentKind.Stock)
            .ToDictionaryAsync(x => x.CompanyId!.Value, cancellationToken);

        var storedCompanies = await dbContext.Companies.AsNoTracking().ToListAsync(cancellationToken);
        var companies = storedCompanies
            .Select(x => (Company: x, Stock: StockListingOf(x, stockByCompanyId)))
            .Where(x => onlyTickers is null || onlyTickers.Contains(x.Stock.Ticker.Symbol))
            .OrderBy(x => x.Stock.Ticker.Symbol, StringComparer.Ordinal)
            .ToList();
        var companyIds = companies.Select(x => x.Company.Id).ToList();
        var instrumentIds = companies.Select(x => x.Stock.Id).ToList();

        var statements = await dbContext.Statements.AsNoTracking()
            .Where(x => x.PublishedAt == null || x.PublishedAt <= x.FetchedAt)
            .Where(x => knownOn == null || (x.PublishedAt ?? x.Period) <= knownOn)
            .OfType<StandardStatement>()
            .Where(x => companyIds.Contains(x.CompanyId))
            .ToListAsync(cancellationToken);
        var statementsByCompanyId = statements.ToLookup(x => x.CompanyId);
        var prices = await dbContext.DailyPrices.AsNoTracking()
            .Where(x => instrumentIds.Contains(x.InstrumentId))
            .Select(x => new { x.InstrumentId, Point = new PricePoint(x.Date, x.Close) })
            .ToListAsync(cancellationToken);
        var pricesByInstrumentId = prices.ToLookup(x => x.InstrumentId, x => x.Point);

        return
        [
            .. companies
                .Select(x => CompanyPipeline.Evaluate(
                    x.Stock.Ticker.Symbol,
                    () => InputsOf(statementsByCompanyId[x.Company.Id], pricesByInstrumentId[x.Stock.Id], knownOn),
                    indexPrices,
                    riskFreeRate)),
        ];
    }

    private static Instrument StockListingOf(Company company, IReadOnlyDictionary<Guid, Instrument> stockByCompanyId) =>
        stockByCompanyId.TryGetValue(company.Id, out var stock)
            ? stock
            : throw new InvalidOperationException($"company {company.Slug} has no stock listing");

    private static CompanyInputs InputsOf(IEnumerable<StandardStatement> statements, IEnumerable<PricePoint> prices, DateOnly? knownOn) =>
        new(
            [
                .. statements
                    .GroupBy(x => x.Period)
                    .Select(x => KnownVersion.Of(x, y => y.FetchedAt, knownOn))
                    .OrderBy(x => x.Period)
                    .Select(Quarter.From),
            ],
            new PriceSeries(prices));

    private async Task<PriceSeries> ReadBetaIndexPricesAsync(CancellationToken cancellationToken)
    {
        var ticker = new Ticker(MarketConstants.BetaIndexTicker);
        var betaIndex = await dbContext.Instruments.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Kind == InstrumentKind.Index && x.Ticker == ticker, cancellationToken)
            ?? throw new InvalidOperationException($"index instrument {MarketConstants.BetaIndexTicker} is missing from the database; beta cannot be estimated by regression without it");

        var prices = await ReadPricesAsync(betaIndex.Id, cancellationToken);
        return prices.IsEmpty ? throw new InvalidOperationException($"index {MarketConstants.BetaIndexTicker} has no prices in the database") : prices;
    }

    private async Task<RiskFreeRate> ReadRiskFreeRateAsync(string code, DateOnly? knownOn, CancellationToken cancellationToken)
    {
        var indicator = await dbContext.MacroIndicators.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Country == RiskFreeRateIndicator.Country && x.Code == code, cancellationToken)
            ?? throw new InvalidOperationException($"indicator {code} is missing from the database; the risk-free rate is never guessed");
        if (indicator.Unit != MacroUnit.Percent)
        {
            throw new InvalidOperationException($"{code} is in {indicator.Unit}, expected {MacroUnit.Percent}");
        }

        var values = await dbContext.MacroIndicatorValues.AsNoTracking()
            .Where(x => x.IndicatorId == indicator.Id)
            .ToListAsync(cancellationToken);
        var entries = values
            .GroupBy(x => x.Period)
            .Select(x => KnownVersion.Of(x, y => y.FetchedAt, knownOn))
            .OrderBy(x => x.Period)
            .Select(x => new RiskFreeRateEntry(x.Period, x.Value / 100))
            .ToList();

        return entries.Count == 0
            ? throw new InvalidOperationException($"indicator {code} has no values in the database")
            : new RiskFreeRate(entries);
    }

    public async Task<PriceSeries> ReadPricesAsync(Guid instrumentId, CancellationToken cancellationToken)
    {
        var points = await dbContext.DailyPrices.AsNoTracking()
            .Where(x => x.InstrumentId == instrumentId)
            .Select(x => new PricePoint(x.Date, x.Close))
            .ToListAsync(cancellationToken);
        return new PriceSeries(points);
    }
}
