namespace StockInsight.Infrastructure.Providers.ExchangeRates.Models;

public sealed record ExchangeRateDto(string Code, string Name, double Mid);
