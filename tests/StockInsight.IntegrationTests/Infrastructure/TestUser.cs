namespace StockInsight.IntegrationTests.Infrastructure;

public sealed record TestUser(Guid Id, string UserName, string Email)
{
    public static readonly TestUser Default = new(new Guid("6f1c2c8e-4b7a-4d0e-9a51-3c2f0b7d9e10"), "integration-test", "integration-test@test.localhost");

    public static TestUser Unique() => new(Guid.NewGuid(), $"user-{Guid.NewGuid():N}"[..13], $"{Guid.NewGuid():N}@test.localhost");
}
