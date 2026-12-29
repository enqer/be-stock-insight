using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockInsight.Domain.Aggregates.Instruments;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Portfolios.Enums;

namespace StockInsight.Infrastructure.Persistence.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable(x =>
        {
            x.HasCheckConstraint(
                "ck_transactions_trade_has_instrument",
                $"(kind IN ({(int)TransactionKind.Buy}, {(int)TransactionKind.Sell})) = (instrument_id IS NOT NULL AND quantity IS NOT NULL AND price IS NOT NULL)");
            x.HasCheckConstraint(
                "ck_transactions_dividend_has_instrument",
                $"kind <> {(int)TransactionKind.Dividend} OR instrument_id IS NOT NULL");
            x.HasCheckConstraint(
                "ck_transactions_split_has_share_counts",
                $"(kind = {(int)TransactionKind.Split}) = (instrument_id IS NOT NULL AND split_old_shares IS NOT NULL AND split_new_shares IS NOT NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasOne<Portfolio>()
            .WithMany(x => x.Transactions)
            .HasForeignKey(x => x.PortfolioId)
            .OnDelete(DeleteBehavior.ClientCascade);
        builder.HasIndex(x => new { x.PortfolioId, x.Sequence }).IsUnique();
        builder.HasIndex(x => new { x.PortfolioId, x.RequestId }).IsUnique().HasFilter("request_id IS NOT NULL");

        builder.HasOne<Instrument>()
            .WithMany()
            .HasForeignKey(x => x.InstrumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
