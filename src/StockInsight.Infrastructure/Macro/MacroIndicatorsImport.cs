using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Time;

namespace StockInsight.Infrastructure.Macro;

public sealed class MacroIndicatorsImport(AppDbContext dbContext, TimeProvider time)
{
    public async Task<int> ImportAsync(
        string country,
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Period, double Value)>> series,
        CancellationToken cancellationToken)
    {
        var today = MarketTime.Today(time);
        var normalizedCountry = NormalizeCode(country);
        var seriesByCode = series.ToDictionary(x => NormalizeCode(x.Key), x => x.Value);

        var indicatorsByCode = await GetOrCreateIndicatorsAsync(normalizedCountry, seriesByCode.Keys, cancellationToken);
        var addedValues = await AddChangedValuesAsync(normalizedCountry, indicatorsByCode, seriesByCode, today, cancellationToken);
        ApplyDescriptions(normalizedCountry, indicatorsByCode);

        await dbContext.SaveChangesAsync(cancellationToken);
        return addedValues;
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private async Task<Dictionary<string, MacroIndicator>> GetOrCreateIndicatorsAsync(
        string country, IEnumerable<string> codes, CancellationToken cancellationToken)
    {
        var indicatorsByCode = await dbContext.MacroIndicators.Where(x => x.Country == country).ToDictionaryAsync(x => x.Code, cancellationToken);
        foreach (var code in codes.Where(x => !indicatorsByCode.ContainsKey(x)))
        {
            var indicator = MacroIndicator.Create(country, code);
            dbContext.MacroIndicators.Add(indicator);
            indicatorsByCode[indicator.Code] = indicator;
        }

        return indicatorsByCode;
    }

    private async Task<int> AddChangedValuesAsync(
        string country,
        IReadOnlyDictionary<string, MacroIndicator> indicatorsByCode,
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Period, double Value)>> seriesByCode,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var indicatorIds = seriesByCode.Keys.Select(x => indicatorsByCode[x].Id).ToList();
        var storedValues = await dbContext.MacroIndicatorValues.AsNoTracking().Where(x => indicatorIds.Contains(x.IndicatorId)).ToListAsync(cancellationToken);
        var latestStoredValues = storedValues
            .GroupBy(x => (x.IndicatorId, x.Period))
            .ToDictionary(x => x.Key, x => x.MaxBy(y => y.FetchedAt)!);

        var added = 0;
        foreach (var (code, points) in seriesByCode)
        {
            var indicator = indicatorsByCode[code];
            foreach (var (period, value) in points)
            {
                if (latestStoredValues.TryGetValue((indicator.Id, period), out var stored))
                {
                    if (stored.Value == value)
                    {
                        continue;
                    }

                    if (stored.FetchedAt == today)
                    {
                        throw new InvalidDataException($"{country}/{indicator.Code}: period {period:yyyy-MM-dd} changed again on the same day {today:yyyy-MM-dd}");
                    }
                }

                var version = MacroIndicatorValue.Create(indicator.Id, period, today, value);
                dbContext.MacroIndicatorValues.Add(version);
                latestStoredValues[(indicator.Id, period)] = version;
                added++;
            }
        }

        return added;
    }

    private static void ApplyDescriptions(string country, IReadOnlyDictionary<string, MacroIndicator> indicatorsByCode)
    {
        foreach (var description in MacroIndicatorDescriptions.Load().Where(x => x.Country == country))
        {
            if (indicatorsByCode.TryGetValue(description.Code, out var indicator))
            {
                indicator.Describe(description.Name, description.Kind, description.Unit);
            }
        }
    }
}
