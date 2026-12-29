namespace StockInsight.Features.Instruments.GetInstrumentPrices.Models;

public sealed class InstrumentRow
{
    public const string Sql = """
        SELECT id
        FROM instruments
        WHERE ticker = @Ticker
        """;

    public Guid Id { get; init; }
}
