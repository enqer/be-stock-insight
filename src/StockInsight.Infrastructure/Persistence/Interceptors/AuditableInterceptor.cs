using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using StockInsight.Domain.Aggregates.Common;

namespace StockInsight.Infrastructure.Persistence.Interceptors;

public class AuditableInterceptor(TimeProvider time, Guid userId) : SaveChangesInterceptor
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
        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    MarkCreated(entry.Entity, now);
                    break;
                case EntityState.Modified:
                    MarkUpdated(entry.Entity, now);
                    break;
                case EntityState.Deleted:
                    SoftDelete(entry, now);
                    break;
            }
        }
    }

    private void MarkCreated(AuditableEntity entity, DateTimeOffset now)
    {
        entity.CreatedById = userId;
        entity.CreatedAt = now;
        MarkUpdated(entity, now);
    }

    private void MarkUpdated(AuditableEntity entity, DateTimeOffset now)
    {
        entity.UpdatedById = userId;
        entity.UpdatedAt = now;
    }

    private void SoftDelete(EntityEntry<AuditableEntity> entry, DateTimeOffset now)
    {
        entry.State = EntityState.Modified;
        entry.Entity.DeletedById = userId;
        entry.Entity.DeletedAt = now;
    }
}
