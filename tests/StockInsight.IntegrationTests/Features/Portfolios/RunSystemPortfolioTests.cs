using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Features.Decisions.Common;
using StockInsight.Features.Portfolios.Common;
using StockInsight.Features.Portfolios.RunSystemPortfolio;
using StockInsight.Infrastructure.Persistence;
using StockInsight.IntegrationTests.Infrastructure;
using StockInsight.Tests.Shared;

namespace StockInsight.IntegrationTests.Features.Portfolios;

[Collection(nameof(SystemPortfolioJobCollection))]
public sealed class RunSystemPortfolioTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    [Fact]
    public async Task Should_WaitWithoutOpeningPortfolio_When_NoStockHasClosedSessionYet()
    {
        // Arrange
        await ResetSystemPortfolioAsync();

        // Act
        await RunOnAsync(new DateOnly(1990, 1, 2));

        // Assert
        (await SystemPortfolioAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task Should_StopTrading_When_SystemPortfolioWasDeleted()
    {
        // Arrange
        await ResetSystemPortfolioAsync();
        await SeedSessionsAsync(withStockCloses: true, new DateOnly(2045, 1, 16));
        var portfolio = Portfolio.Create(SystemPortfolio.Name, User.SystemId);
        portfolio.Deposit(new DateOnly(2045, 1, 16), SystemPortfolio.StartingCapital);
        await SeedAsync(dbContext => dbContext.Portfolios.Add(portfolio));
        await SeedAsync(dbContext => dbContext.Portfolios.Remove(dbContext.Portfolios.Single(x => x.Id == portfolio.Id)));

        // Act
        await RunOnAsync(new DateOnly(2045, 1, 20));

        // Assert
        (await DecisionsAsync(portfolio.Id)).ShouldBeEmpty();
        (await SystemPortfolioAsync()).ShouldNotBeNull().Id.ShouldBe(portfolio.Id);
    }

    [Fact]
    public async Task Should_OpenAtLatestClosedSessionAndCatchUpMonthly_When_JobRunsAgainMonthsLater()
    {
        // Arrange
        await ResetSystemPortfolioAsync();
        var latestClosedSession = new DateOnly(2040, 1, 16);
        var firstRun = new DateOnly(2040, 1, 20);
        await SeedSessionsAsync(
            withStockCloses: true, latestClosedSession, firstRun, new DateOnly(2040, 2, 17), new DateOnly(2040, 3, 16), new DateOnly(2040, 4, 16));
        await RunOnAsync(firstRun);
        var openedOn = await DecisionsAsync((await SystemPortfolioAsync()).ShouldNotBeNull().Id);

        // Act
        await RunOnAsync(new DateOnly(2040, 4, 20));

        // Assert
        openedOn.ShouldBe([(latestClosedSession, latestClosedSession)]);
        var portfolio = (await SystemPortfolioAsync()).ShouldNotBeNull();
        (await DecisionsAsync(portfolio.Id)).ShouldBe(
        [
            (latestClosedSession, latestClosedSession),
            (new DateOnly(2040, 2, 16), new DateOnly(2040, 2, 17)),
            (new DateOnly(2040, 3, 16), new DateOnly(2040, 3, 16)),
            (new DateOnly(2040, 4, 16), new DateOnly(2040, 4, 16)),
        ]);
        portfolio.Transactions.ShouldHaveSingleItem().Amount.ShouldBe(SystemPortfolio.StartingCapital);
    }

    [Fact]
    public async Task Should_WaitForStockCloses_When_SessionHasOnlyIndexClose()
    {
        // Arrange
        await ResetSystemPortfolioAsync();
        var firstSession = new DateOnly(2050, 1, 17);
        var nextSession = new DateOnly(2050, 2, 17);
        await SeedSessionsAsync(withStockCloses: true, firstSession);
        await SeedSessionsAsync(withStockCloses: false, nextSession);
        await RunOnAsync(new DateOnly(2050, 1, 20));

        // Act
        await RunOnAsync(new DateOnly(2050, 2, 25));
        var beforeStockCloses = await DecisionsAsync((await SystemPortfolioAsync()).ShouldNotBeNull().Id);
        await SeedStockCloseAsync(nextSession);
        await RunOnAsync(new DateOnly(2050, 2, 25));

        // Assert
        beforeStockCloses.ShouldBe([(firstSession, firstSession)]);
        (await DecisionsAsync((await SystemPortfolioAsync()).ShouldNotBeNull().Id)).ShouldBe([(firstSession, firstSession), (nextSession, nextSession)]);
    }

    [Fact]
    public async Task Should_WaitForClosedSession_When_OnlySessionAfterDecisionDateIsToday()
    {
        // Arrange
        await ResetSystemPortfolioAsync();
        var firstSession = new DateOnly(2055, 1, 18);
        var today = new DateOnly(2055, 2, 25);
        await SeedSessionsAsync(withStockCloses: true, firstSession, today);
        await RunOnAsync(new DateOnly(2055, 1, 20));

        // Act
        await RunOnAsync(today);

        // Assert
        (await DecisionsAsync((await SystemPortfolioAsync()).ShouldNotBeNull().Id)).ShouldBe([(firstSession, firstSession)]);
    }

    [Fact]
    public async Task Should_DecideForExistingPortfolio_When_PortfolioExistsWithoutDecisions()
    {
        // Arrange
        await ResetSystemPortfolioAsync();
        var session = new DateOnly(2060, 1, 19);
        await SeedSessionsAsync(withStockCloses: true, session);
        var existing = Portfolio.Create(SystemPortfolio.Name, User.SystemId);
        existing.Deposit(session, SystemPortfolio.StartingCapital);
        await SeedAsync(dbContext => dbContext.Portfolios.Add(existing));

        // Act
        await RunOnAsync(new DateOnly(2060, 1, 21));

        // Assert
        (await SystemPortfolioAsync()).ShouldNotBeNull().Id.ShouldBe(existing.Id);
        (await DecisionsAsync(existing.Id)).ShouldBe([(session, session)]);
    }

    private async Task RunOnAsync(DateOnly today)
    {
        await using var dbContext = CreateDbContext();
        await using var dataSource = NpgsqlDataSource.Create(_factory.ConnectionString);
        await new RunSystemPortfolio.Handler(
                dbContext, new SqlRepository(dataSource), new DecisionUniverseLoader(dbContext), new FixedTime(today), NullLogger<RunSystemPortfolio.Handler>.Instance)
            .HandleAsync(TestContext.Current.CancellationToken);
    }

    private async Task SeedSessionsAsync(bool withStockCloses, params DateOnly[] sessions)
    {
        var (betaIndexId, riskFreeRateId) = await EnsureBetaIndexAndRiskFreeRateAsync();
        await SeedAsync(dbContext =>
        {
            dbContext.DailyPrices.AddRange(sessions.Select(x => DailyPrice.Create(betaIndexId, x, 1000, volume: null)));
            dbContext.MacroIndicatorValues.AddRange(sessions.Select(x => MacroIndicatorValue.Create(riskFreeRateId, x, x, 5.0)));
        });
        if (withStockCloses)
        {
            await SeedStockAsync(FinancialProfile.Standard, _ => [], [.. sessions.Select(x => (x, 10.0))]);
        }
    }

    private Task SeedStockCloseAsync(DateOnly session) => SeedStockAsync(FinancialProfile.Standard, _ => [], (session, 10.0));

    private async Task ResetSystemPortfolioAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Database.ExecuteSqlAsync($"""
            DELETE FROM decision_runs WHERE portfolio_id IN (SELECT id FROM portfolios WHERE owner_id = {User.SystemId});
            DELETE FROM transactions WHERE portfolio_id IN (SELECT id FROM portfolios WHERE owner_id = {User.SystemId});
            DELETE FROM portfolios WHERE owner_id = {User.SystemId};
            """, TestContext.Current.CancellationToken);
    }

    private async Task<Portfolio?> SystemPortfolioAsync()
    {
        await using var dbContext = CreateDbContext();
        return await dbContext.Portfolios.AsNoTracking().Include(x => x.Transactions)
            .SingleOrDefaultAsync(x => x.OwnerId == User.SystemId, TestContext.Current.CancellationToken);
    }

    private async Task<List<(DateOnly DecisionDate, DateOnly ExecutedOn)>> DecisionsAsync(Guid portfolioId)
    {
        await using var dbContext = CreateDbContext();
        var runs = await dbContext.DecisionRuns.AsNoTracking()
            .Where(x => x.PortfolioId == portfolioId)
            .OrderBy(x => x.DecisionDate)
            .Select(x => new { x.DecisionDate, x.ExecutedOn })
            .ToListAsync(TestContext.Current.CancellationToken);
        return [.. runs.Select(x => (x.DecisionDate, x.ExecutedOn))];
    }
}
