namespace StockInsight.Infrastructure.Providers.ExchangeRates.Models;

public sealed record ExchangeRateTableDto(DateOnly EffectiveDate, IReadOnlyList<ExchangeRateDto> Rates);
