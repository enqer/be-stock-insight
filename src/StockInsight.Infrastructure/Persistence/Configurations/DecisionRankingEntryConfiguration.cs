using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockInsight.Domain.Aggregates.DecisionRuns;
using StockInsight.Domain.Aggregates.Instruments;

namespace StockInsight.Infrastructure.Persistence.Configurations;

internal sealed class DecisionRankingEntryConfiguration : IEntityTypeConfiguration<DecisionRankingEntry>
{
    public void Configure(EntityTypeBuilder<DecisionRankingEntry> builder)
    {
        builder.HasKey(x => new { x.DecisionRunId, x.Position });
        builder.HasIndex(x => new { x.DecisionRunId, x.InstrumentId }).IsUnique();

        builder.HasOne<DecisionRun>()
            .WithMany(x => x.Ranking)
            .HasForeignKey(x => x.DecisionRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Instrument>()
            .WithMany()
            .HasForeignKey(x => x.InstrumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
