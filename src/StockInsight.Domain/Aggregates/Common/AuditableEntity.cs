namespace StockInsight.Domain.Aggregates.Common;

public abstract class AuditableEntity : IAuditableEntity
{
    public Guid CreatedById { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid UpdatedById { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? DeletedById { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
}
