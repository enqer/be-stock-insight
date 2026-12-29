using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Testcontainers.PostgreSql;

namespace StockInsight.IntegrationTests.Infrastructure;

public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestEnvironment = "Testing";
    private const string HangfireNamespace = "Hangfire";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        StartServer();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(TestEnvironment);
        builder.UseSetting("ConnectionStrings:stockinsight", ConnectionString);
        builder.UseSetting("Authentication:Schemes:Bearer:Authority", TestJwt.Issuer);
        builder.ConfigureTestServices(RemoveHangfireServer);
        builder.ConfigureTestServices(IgnoreRecurringJobs);
        builder.ConfigureTestServices(TrustTestTokens);
    }

    private static void IgnoreRecurringJobs(IServiceCollection services) => services.AddSingleton<IRecurringJobManager, IgnoredRecurringJobs>();

    private static void TrustTestTokens(IServiceCollection services) =>
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                new OpenIdConnectConfiguration { Issuer = TestJwt.Issuer, SigningKeys = { TestJwt.SigningKey } }));

    private static void RemoveHangfireServer(IServiceCollection services)
    {
        var hangfireServers = services
            .Where(x => x.ServiceType == typeof(IHostedService) && ImplementationType(x)?.Namespace == HangfireNamespace)
            .ToList();
        if (hangfireServers.Count == 0)
        {
            var hostedServices = services.Where(x => x.ServiceType == typeof(IHostedService)).Select(x => ImplementationType(x)?.FullName);
            throw new InvalidOperationException($"Hangfire server registration not found; jobs could run during integration tests. Hosted services: {string.Join(", ", hostedServices)}");
        }

        foreach (var hangfireServer in hangfireServers)
        {
            services.Remove(hangfireServer);
        }
    }

    private static Type? ImplementationType(ServiceDescriptor descriptor) =>
        descriptor.ImplementationType ?? descriptor.ImplementationFactory?.Method.DeclaringType ?? descriptor.ImplementationInstance?.GetType();
}
