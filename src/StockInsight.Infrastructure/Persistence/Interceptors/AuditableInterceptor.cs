using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using StockInsight.Domain.Aggregates.Common;

namespace StockInsight.Infrastructure.Persistence.Interceptors;

public class AuditableInterceptor(TimeProvider time, Func<Guid> currentUserId) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Audit(eventData.Context!);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Audit(eventData.Context!);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Audit(DbContext context)
    {
        var now = time.GetUtcNow();
        var userId = currentUserId();
        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    MarkCreated(entry, userId, now);
                    break;
                case EntityState.Modified:
                    MarkUpdated(entry, userId, now);
                    break;
                case EntityState.Deleted:
                    SoftDelete(entry, userId, now);
                    break;
            }
        }
    }

    private static void MarkCreated(EntityEntry<IAuditableEntity> entry, Guid userId, DateTimeOffset now)
    {
        entry.Property(x => x.CreatedById).CurrentValue = userId;
        entry.Property(x => x.CreatedAt).CurrentValue = now;
        MarkUpdated(entry, userId, now);
    }

    private static void MarkUpdated(EntityEntry<IAuditableEntity> entry, Guid userId, DateTimeOffset now)
    {
        entry.Property(x => x.UpdatedById).CurrentValue = userId;
        entry.Property(x => x.UpdatedAt).CurrentValue = now;
    }

    private static void SoftDelete(EntityEntry<IAuditableEntity> entry, Guid userId, DateTimeOffset now)
    {
        entry.State = EntityState.Modified;
        entry.Property(x => x.DeletedById).CurrentValue = userId;
        entry.Property(x => x.DeletedAt).CurrentValue = now;
    }
}
