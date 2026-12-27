namespace StockInsight.Features.Portfolios.GetPortfolios.Models;

public sealed class PortfolioRow
{
    public const string Sql = """
        SELECT id, name
        FROM portfolios
        WHERE owner_id = @OwnerId AND deleted_at IS NULL
        ORDER BY created_at, id
        """;

    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
}
