namespace StockInsight.Infrastructure.Identity;

public interface ICurrentUser
{
    Guid Id { get; }
}
