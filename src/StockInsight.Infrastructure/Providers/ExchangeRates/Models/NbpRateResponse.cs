namespace StockInsight.Infrastructure.Providers.ExchangeRates.Models;

internal sealed record NbpRateResponse(string Code, string? Currency, string? Country, double Mid);
