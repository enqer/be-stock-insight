using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;

namespace StockInsight.Infrastructure.Persistence.Configurations;

internal sealed class PortfolioConfiguration : IEntityTypeConfiguration<Portfolio>
{
    public void Configure(EntityTypeBuilder<Portfolio> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name).HasMaxLength(Portfolio.MaxNameLength);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.OwnerId);
        builder.HasIndex(x => x.OwnerId, "SystemOwner").HasDatabaseName("ix_portfolios_system_owner").IsUnique().HasFilter($"owner_id = '{User.SystemId}'");
    }
}
