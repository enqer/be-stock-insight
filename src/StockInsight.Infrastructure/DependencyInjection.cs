using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using StockInsight.Infrastructure.Identity;
using StockInsight.Infrastructure.Macro;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Persistence.Interceptors;
using StockInsight.Infrastructure.Providers.Browser;
using StockInsight.Infrastructure.Providers.ExchangeRates;
using StockInsight.Infrastructure.Providers.Financial;
using StockInsight.Infrastructure.Providers.Financial.StockWatch;
using StockInsight.Infrastructure.Seeds;

namespace StockInsight.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(AppDbContext.ConnectionName)!;

        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.AddPersistence(connectionString);
        builder.Services.AddJobScheduling(connectionString);
        builder.Services.AddFinancialProvider();
        builder.Services.AddExchangeRateProvider();
        builder.Services.AddDevelopmentSeeds();
        builder.Services.AddScoped<MacroIndicatorsImport>();

        return builder;
    }

    private static void AddPersistence(this IHostApplicationBuilder builder, string connectionString)
    {
        var dataSource = NpgsqlDataSource.Create(connectionString);
        builder.Services.AddSingleton(_ => dataSource);
        builder.Services.AddDbContext<AppDbContext>((services, x) =>
        {
            var currentUser = services.GetRequiredService<ICurrentUser>();
            x.UseNpgsql(dataSource).AddInterceptors(new AuditableInterceptor(services.GetRequiredService<TimeProvider>(), () => currentUser.Id));
        });
        builder.EnrichNpgsqlDbContext<AppDbContext>(x => x.DisableRetry = true);
        builder.Services.AddSingleton<ISqlRepository, SqlRepository>();
    }

    private static void AddJobScheduling(this IServiceCollection services, string connectionString)
    {
        const int skipWhenAlreadyRunning = 0;
        var lockLongerThanFullSynchronization = TimeSpan.FromHours(1);
        services.AddHangfire(config => config
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseFilter(new AutomaticRetryAttribute { Attempts = 0 })
            .UseFilter(new DisableConcurrentExecutionAttribute(timeoutInSeconds: skipWhenAlreadyRunning))
            .UsePostgreSqlStorage(
                options => options.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions
                {
                    SchemaName = "hangfire",
                    UseSlidingInvisibilityTimeout = true,
                    DistributedLockTimeout = lockLongerThanFullSynchronization,
                }));
    }

    private static void AddFinancialProvider(this IServiceCollection services)
    {
        services.AddOptions<FinancialProviderOptions>()
            .BindConfiguration(FinancialProviderOptions.Section)
            .Validate(x => !string.IsNullOrWhiteSpace(x.CompaniesUrl) && !string.IsNullOrWhiteSpace(x.StatementUrl),
                $"missing StockWatch URLs in section '{FinancialProviderOptions.Section}'")
            .ValidateOnStart();
        services.AddScoped<PlaywrightBrowser>();
        services.AddScoped<IFinancialProvider, StockWatchFinancialProvider>();
    }

    private static void AddExchangeRateProvider(this IServiceCollection services)
    {
        services.AddOptions<ExchangeRateProviderOptions>()
            .BindConfiguration(ExchangeRateProviderOptions.Section)
            .Validate(x => Uri.IsWellFormedUriString(x.BaseUrl, UriKind.Absolute),
                $"missing NBP API base URL in section '{ExchangeRateProviderOptions.Section}'")
            .ValidateOnStart();
        services.AddHttpClient<IExchangeRateProvider, NbpExchangeRateProvider>((serviceProvider, client) =>
            client.BaseAddress = new Uri(serviceProvider.GetRequiredService<IOptions<ExchangeRateProviderOptions>>().Value.BaseUrl));
    }

    private static void AddDevelopmentSeeds(this IServiceCollection services)
    {
        services.AddOptions<HistoricalPricesSeedOptions>().BindConfiguration(HistoricalPricesSeedOptions.Section);
        services.AddScoped<HistoricalPricesSeed>();
        services.AddOptions<MacroIndicatorsSeedOptions>().BindConfiguration(MacroIndicatorsSeedOptions.Section);
        services.AddScoped<MacroIndicatorsSeed>();
    }
}
