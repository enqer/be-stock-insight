namespace StockInsight.Infrastructure.Providers.ExchangeRates.Models;

internal sealed record NbpTableResponse(DateOnly EffectiveDate, IReadOnlyList<NbpRateResponse> Rates);
