using Microsoft.EntityFrameworkCore;
using StockInsight.Domain.Aggregates.Common;
using StockInsight.Domain.Aggregates.Companies;
using StockInsight.Domain.Aggregates.DailyPrices;
using StockInsight.Domain.Aggregates.DecisionRuns;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Macro;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Sectors;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Domain.Aggregates.Watchlists;

namespace StockInsight.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string ConnectionName = "stockinsight";

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Statement> Statements => Set<Statement>();
    public DbSet<Sector> Sectors => Set<Sector>();
    public DbSet<Instrument> Instruments => Set<Instrument>();
    public DbSet<DailyPrice> DailyPrices => Set<DailyPrice>();
    public DbSet<MacroIndicator> MacroIndicators => Set<MacroIndicator>();
    public DbSet<MacroIndicatorValue> MacroIndicatorValues => Set<MacroIndicatorValue>();
    public DbSet<Portfolio> Portfolios => Set<Portfolio>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<DecisionRun> DecisionRuns => Set<DecisionRun>();
    public DbSet<DecisionVerdict> DecisionVerdicts => Set<DecisionVerdict>();
    public DbSet<DecisionRankingEntry> DecisionRankingEntries => Set<DecisionRankingEntry>();
    public DbSet<User> Users => Set<User>();
    public DbSet<WatchlistEntry> WatchlistEntries => Set<WatchlistEntry>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSnakeCaseNamingConvention();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<decimal>().HaveColumnType("numeric");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ReferenceUsersFromAuditColumns(modelBuilder);
    }

    private static void ReferenceUsersFromAuditColumns(ModelBuilder modelBuilder)
    {
        var auditableRoots = modelBuilder.Model.GetEntityTypes()
            .Where(x => x.BaseType is null && x.ClrType.IsAssignableTo(typeof(IAuditableEntity)))
            .Select(x => x.ClrType)
            .ToList();
        foreach (var auditable in auditableRoots)
        {
            foreach (var column in new[] { nameof(IAuditableEntity.CreatedById), nameof(IAuditableEntity.UpdatedById), nameof(IAuditableEntity.DeletedById) })
            {
                modelBuilder.Entity(auditable).HasOne(typeof(User)).WithMany().HasForeignKey(column).OnDelete(DeleteBehavior.Restrict);
            }
        }
    }
}
