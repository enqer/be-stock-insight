using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using StockInsight.Infrastructure.Persistence;

namespace StockInsight.IntegrationTests.Infrastructure;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest(IntegrationTestWebAppFactory factory)
{
    protected static readonly JsonSerializerOptions ApiJson = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected HttpClient CreateClient() => factory.CreateClient();

    protected async Task SeedAsync(Action<AppDbContext> addEntities)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        addEntities(dbContext);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
