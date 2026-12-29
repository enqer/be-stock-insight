namespace StockInsight.Domain.Aggregates.Common;

public interface IAuditableEntity
{
    Guid CreatedById { get; }
    DateTimeOffset CreatedAt { get; }
    Guid UpdatedById { get; }
    DateTimeOffset UpdatedAt { get; }
    Guid? DeletedById { get; }
    DateTimeOffset? DeletedAt { get; }
}
