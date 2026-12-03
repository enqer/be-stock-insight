using Microsoft.EntityFrameworkCore;
using Npgsql;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.ValueObjects;
using StockInsight.Infrastructure.Persistence;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Persistence;

public sealed class MigrationTriggersTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string ApplicationTriggers = """
        SELECT trigger.tgname AS "Value"
        FROM pg_trigger trigger
        INNER JOIN pg_class source_table ON source_table.oid = trigger.tgrelid
        INNER JOIN pg_namespace source_schema ON source_schema.oid = source_table.relnamespace
        WHERE NOT trigger.tgisinternal AND source_schema.nspname = 'public'
        """;

    [Fact]
    public async Task Should_MakeSourceTablesAppendOnly_When_ApiAppliedMigrationsAtStartup()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ticker = UniqueTicker();
        var index = Instrument.Index(new Ticker(ticker), ticker);
        await SeedAsync(dbContext =>
        {
            dbContext.Instruments.Add(index);
            dbContext.DailyPrices.Add(DailyPrice.Create(index.Id, new DateOnly(2026, 1, 2), 100, volume: null));
        });
        await using var dbContext = CreateDbContext();

        // Act
        var triggers = await dbContext.Database.SqlQueryRaw<string>(ApplicationTriggers).ToListAsync(cancellationToken);
        var updatePrice = () => InRolledBackTransactionAsync(dbContext, $"UPDATE daily_prices SET close = 101 WHERE instrument_id = {index.Id}");
        var truncatePrices = () => InRolledBackTransactionAsync(dbContext, $"TRUNCATE daily_prices");

        // Assert
        triggers.ShouldBe(
            [
                "statements_append_only", "daily_prices_append_only", "macro_indicator_values_append_only",
                "statements_no_truncate", "daily_prices_no_truncate", "macro_indicator_values_no_truncate",
            ],
            ignoreOrder: true);
        await Should.ThrowAsync<PostgresException>(updatePrice);
        await Should.ThrowAsync<PostgresException>(truncatePrices);
    }

    private static async Task InRolledBackTransactionAsync(AppDbContext dbContext, FormattableString sql)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await dbContext.Database.ExecuteSqlAsync(sql, TestContext.Current.CancellationToken);
    }
}
