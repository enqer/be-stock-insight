using Microsoft.EntityFrameworkCore;
using Npgsql;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Tests.Builders;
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
    public async Task Should_CreateOnlyAppendOnlyTriggers_When_ApiAppliedMigrationsAtStartup()
    {
        // Arrange
        await using var dbContext = CreateDbContext();

        // Act
        var triggers = await dbContext.Database.SqlQueryRaw<string>(ApplicationTriggers).ToListAsync(TestContext.Current.CancellationToken);

        // Assert
        triggers.ShouldBe(
            [
                "statements_append_only", "daily_prices_append_only", "macro_indicator_values_append_only",
                "statements_no_truncate", "daily_prices_no_truncate", "macro_indicator_values_no_truncate",
            ],
            ignoreOrder: true);
    }

    [Theory]
    [InlineData("UPDATE statements SET fetched_at = fetched_at")]
    [InlineData("DELETE FROM statements")]
    [InlineData("TRUNCATE statements")]
    [InlineData("UPDATE daily_prices SET close = close + 1")]
    [InlineData("DELETE FROM daily_prices")]
    [InlineData("TRUNCATE daily_prices")]
    [InlineData("UPDATE macro_indicator_values SET value = value + 1")]
    [InlineData("DELETE FROM macro_indicator_values")]
    [InlineData("TRUNCATE macro_indicator_values")]
    public async Task Should_RejectChange_When_SourceRowsAreUpdatedDeletedOrTruncated(string sql)
    {
        // Arrange
        await SeedOneRowInEverySourceTableAsync();
        await using var dbContext = CreateDbContext();

        // Act
        var change = () => InRolledBackTransactionAsync(dbContext, sql);

        // Assert
        var exception = await Should.ThrowAsync<PostgresException>(change);
        exception.SqlState.ShouldBe(PostgresErrorCodes.RaiseException);
        exception.MessageText.ShouldContain("is append-only");
    }

    private async Task SeedOneRowInEverySourceTableAsync()
    {
        var day = new DateOnly(2026, 1, 2);
        await SeedStockAsync(
            FinancialProfile.Standard, companyId => [TestStatements.Create<StandardStatement>(null, companyId, new DateOnly(2025, 12, 31), day, day)], (day, 100));
        await ImportMacroAsync(TimeProvider.System, "QT", UniqueCode("TRIG"), [(day, 1.0)]);
    }

    private static async Task InRolledBackTransactionAsync(AppDbContext dbContext, string sql)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken);
    }
}
