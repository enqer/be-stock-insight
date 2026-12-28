using StockInsight.Features.Common;
using StockInsight.Features.Common.Endpoints;
using StockInsight.Features.Common.Handlers;
using StockInsight.Features.Common.Jobs;
using StockInsight.Features.Common.Users;
using StockInsight.Features.Decisions.Common;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StockInsight.Infrastructure.Identity;

namespace StockInsight.Features;

public static class DependencyInjection
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddEndpoints(assembly);
        foreach (var type in assembly.ConcreteTypesOf<IHandler>().Concat(assembly.ConcreteTypesOf<IJob>()))
        {
            services.TryAddScoped(type);
        }

        services.TryAddScoped<DecisionUniverseLoader>();
        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.TryAddScoped<ICurrentUser, HttpCurrentUser>();

        return services;
    }

    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app) => app.MapEndpoints();

    public static IRecurringJobManager ScheduleFeatureJobs(this IRecurringJobManager manager, IConfiguration configuration)
    {
        manager.ScheduleJobs(typeof(DependencyInjection).Assembly, configuration);
        manager.Trigger(nameof(Portfolios.RunSystemPortfolio.RunSystemPortfolio));
        return manager;
    }
}
