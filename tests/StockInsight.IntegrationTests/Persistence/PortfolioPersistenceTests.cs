using Microsoft.EntityFrameworkCore;
using Npgsql;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.Companies.Enums;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.ValueObjects;
using StockInsight.Infrastructure.Persistence;
using StockInsight.IntegrationTests.Infrastructure;
using StockInsight.Tests.Shared;

namespace StockInsight.IntegrationTests.Persistence;

public sealed class PortfolioPersistenceTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateOnly _monday = new(2026, 11, 9);
    private const decimal Deposited = 100_000m;
    private const decimal BoughtQuantity = 2.5m;
    private const decimal BuyPrice = 15_000m;
    private const decimal BuyFee = 146.25m;

    [Fact]
    public async Task Should_RejectHardDelete_When_PortfolioHasTransactions()
    {
        // Arrange
        var owner = await SeedUserAsync();
        var portfolioId = await SeedPortfolioAsync(owner, x => x.Deposit(_monday, Deposited));
        await using var dbContext = CreateDbContext();

        // Act
        var hardDelete = () => dbContext.Database.ExecuteSqlAsync($"DELETE FROM portfolios WHERE id = {portfolioId}", TestContext.Current.CancellationToken);

        // Assert
        (await Should.ThrowAsync<PostgresException>(hardDelete)).SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    [Fact]
    public async Task Should_RoundTripPortfolioWithItsHoldings_When_PortfolioIsReloaded()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var (id, instrumentId) = await CreateFundedPortfolioAsync(cancellationToken);
        await using var dbContext = CreateDbContext();

        // Act
        var portfolio = await LoadAsync(dbContext, id, cancellationToken);

        // Assert
        portfolio.Holdings().Cash.ShouldBe(Deposited - BoughtQuantity * BuyPrice - BuyFee);
        portfolio.Holdings().Positions[instrumentId].ShouldBe(BoughtQuantity);
    }

    [Fact]
    public async Task Should_KeepDeletedTransactionButStopCountingIt_When_TransactionIsDeleted()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var (id, _) = await CreateFundedPortfolioAsync(cancellationToken);

        // Act
        await using (var dbContext = CreateDbContext())
        {
            var portfolio = await LoadAsync(dbContext, id, cancellationToken);
            portfolio.DeleteTransaction(portfolio.Transactions.Single(x => x.Kind == TransactionKind.Buy).Id);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        await using var reloadedContext = CreateDbContext();
        var reloaded = await LoadAsync(reloadedContext, id, cancellationToken);
        var deletedBuy = await reloadedContext.Transactions.SingleAsync(x => x.PortfolioId == id && x.Kind == TransactionKind.Buy, cancellationToken);

        // Assert
        reloaded.Transactions.ShouldHaveSingleItem().Kind.ShouldBe(TransactionKind.Deposit);
        deletedBuy.DeletedAt.ShouldNotBeNull();
        reloaded.Holdings().Cash.ShouldBe(Deposited);
        reloaded.Holdings().Positions.ShouldBeEmpty();
    }

    [Fact]
    public void Should_AuditWithApplicationClock_When_SavingSynchronously()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        using var dbContext = CreateDbContext(new FixedTime(now));
        var owner = NewOwner();
        var portfolio = Portfolio.Create("Audyt", owner.Id);
        dbContext.Users.Add(owner);
        dbContext.Portfolios.Add(portfolio);

        // Act
        dbContext.SaveChanges();

        // Assert
        portfolio.CreatedAt.ShouldBe(now);
        portfolio.UpdatedAt.ShouldBe(now);
    }

    private async Task<(Guid Portfolio, Guid Instrument)> CreateFundedPortfolioAsync(CancellationToken cancellationToken)
    {
        var ticker = UniqueTicker();
        var company = Company.Create(ticker.ToLowerInvariant(), FinancialProfile.Standard);
        var instrument = Instrument.Stock(company.Id, new Ticker(ticker), StockName(ticker), $"PL{ticker}");
        var owner = NewOwner();
        var portfolio = Portfolio.Create("Mój portfel", owner.Id);
        portfolio.Deposit(_monday, Deposited);
        portfolio.Buy(_monday, instrument.Id, BoughtQuantity, BuyPrice, BuyFee);
        await using var dbContext = CreateDbContext();
        dbContext.Companies.Add(company);
        dbContext.Instruments.Add(instrument);
        dbContext.Users.Add(owner);
        dbContext.Portfolios.Add(portfolio);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (portfolio.Id, instrument.Id);
    }

    private static User NewOwner() => User.Create(Guid.NewGuid(), "właściciel", null, DateTimeOffset.UtcNow);

    private static Task<Portfolio> LoadAsync(AppDbContext dbContext, Guid id, CancellationToken cancellationToken) =>
        dbContext.Portfolios.Include(x => x.Transactions).SingleAsync(x => x.Id == id, cancellationToken);
}
