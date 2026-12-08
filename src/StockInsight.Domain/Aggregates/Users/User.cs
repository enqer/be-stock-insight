using StockInsight.Domain.Aggregates.Common;

namespace StockInsight.Domain.Aggregates.Users;

public sealed class User : IAggregateRoot
{
    public static readonly Guid SystemId = new("00000000-0000-0000-0000-000000000001");

    private User()
    {
    }

    public Guid Id { get; private init; }
    public string UserName { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }

    public static User Create(Guid identityId, string userName, string? email, DateTimeOffset createdAt)
    {
        var user = new User { Id = identityId, CreatedAt = createdAt };
        user.UpdateProfile(userName, email);
        return user;
    }

    public void UpdateProfile(string userName, string? email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        UserName = userName.Trim();
        Email = email?.Trim();
    }
}
