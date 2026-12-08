namespace StockInsight.Domain.Aggregates.Common;

public class AuditableEntity
{
    public Guid CreatedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid UpdatedById { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? DeletedById { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
