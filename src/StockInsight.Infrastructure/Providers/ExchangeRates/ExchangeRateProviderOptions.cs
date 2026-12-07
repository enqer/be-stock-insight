namespace StockInsight.Infrastructure.Providers.ExchangeRates;

public sealed class ExchangeRateProviderOptions
{
    public const string Section = "ExchangeRateProvider";

    public string BaseUrl { get; set; } = string.Empty;
}
