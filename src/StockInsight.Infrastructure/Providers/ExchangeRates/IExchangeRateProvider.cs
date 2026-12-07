using StockInsight.Infrastructure.Providers.ExchangeRates.Models;

namespace StockInsight.Infrastructure.Providers.ExchangeRates;

public interface IExchangeRateProvider
{
    Task<ExchangeRateTableDto> FetchLatestTableAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ExchangeRateTableDto>> FetchTablesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}
