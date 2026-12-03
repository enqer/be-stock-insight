using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockInsight.Domain.Aggregates.DecisionRuns;
using StockInsight.Domain.Aggregates.Instruments;

namespace StockInsight.Infrastructure.Persistence.Configurations;

internal sealed class DecisionVerdictConfiguration : IEntityTypeConfiguration<DecisionVerdict>
{
    public void Configure(EntityTypeBuilder<DecisionVerdict> builder)
    {
        builder.HasKey(x => new { x.DecisionRunId, x.InstrumentId });
        builder.Property(x => x.Reason).HasMaxLength(32);

        builder.HasOne<DecisionRun>()
            .WithMany(x => x.Verdicts)
            .HasForeignKey(x => x.DecisionRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Instrument>()
            .WithMany()
            .HasForeignKey(x => x.InstrumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
