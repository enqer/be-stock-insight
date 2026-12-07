using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using StockInsight.Infrastructure.Providers.ExchangeRates.Models;

namespace StockInsight.Infrastructure.Providers.ExchangeRates;

internal sealed class NbpExchangeRateProvider(HttpClient httpClient) : IExchangeRateProvider
{
    private const int MaxDaysPerRequest = 93;
    private const string LatestTablePath = "exchangerates/tables/A/?format=json";

    public async Task<ExchangeRateTableDto> FetchLatestTableAsync(CancellationToken cancellationToken)
    {
        var tables = await httpClient.GetFromJsonAsync<List<NbpTableResponse>>(LatestTablePath, cancellationToken)
            ?? throw new InvalidDataException("NBP returned no latest table A");
        return ToTable(tables.Single());
    }

    public async Task<IReadOnlyList<ExchangeRateTableDto>> FetchTablesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var tables = new List<ExchangeRateTableDto>();
        for (var requestFrom = from; requestFrom <= to; requestFrom = requestFrom.AddDays(MaxDaysPerRequest))
        {
            var requestTo = Min(requestFrom.AddDays(MaxDaysPerRequest - 1), to);
            tables.AddRange(await FetchRangeAsync(requestFrom, requestTo, cancellationToken));
        }

        return tables;
    }

    private async Task<IEnumerable<ExchangeRateTableDto>> FetchRangeAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var path = string.Create(CultureInfo.InvariantCulture, $"exchangerates/tables/A/{from:yyyy-MM-dd}/{to:yyyy-MM-dd}/?format=json");
        using var response = await httpClient.GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        var tables = await response.Content.ReadFromJsonAsync<List<NbpTableResponse>>(cancellationToken) ?? [];
        return tables.Select(ToTable);
    }

    private static ExchangeRateTableDto ToTable(NbpTableResponse table) =>
        new(table.EffectiveDate, [.. table.Rates.GroupBy(x => x.Code).Select(x => OneRatePerCurrency(table.EffectiveDate, x))]);

    private static ExchangeRateDto OneRatePerCurrency(DateOnly effectiveDate, IGrouping<string, NbpRateResponse> entries)
    {
        if (entries.Select(x => x.Mid).Distinct().Count() > 1)
        {
            throw new InvalidDataException($"NBP table A of {effectiveDate:yyyy-MM-dd} lists {entries.Key} more than once with different rates");
        }

        var entry = entries.First();
        return new ExchangeRateDto(entry.Code, entry.Currency ?? entry.Country ?? entry.Code, entry.Mid);
    }

    private static DateOnly Min(DateOnly first, DateOnly second) => first < second ? first : second;
}
