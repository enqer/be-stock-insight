using StockInsight.Domain.Algorithm.Backtest.Performance;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market.Models;
using StockInsight.Domain.Algorithm.Decisions.Pipeline.Models;
using StockInsight.Domain.Tests.Builders;

namespace StockInsight.Domain.Tests.Algorithm.Backtest;

public sealed class BenchmarkTests
{
    [Fact]
    public void Should_RecordEqualWeightedMeanReturnAtStartOfEachPeriodAndSkipCompaniesWithoutPrices()
    {
        // Arrange
        var companyWithoutPrices = Company("C");
        var universe = new[]
        {
            Company("A", (new DateOnly(2020, 1, 31), 10), (new DateOnly(2020, 4, 30), 12)),
            Company("B", (new DateOnly(2020, 1, 31), 10), (new DateOnly(2020, 4, 30), 9)),
            companyWithoutPrices,
        };

        // Act
        var curve = Benchmark.Run(universe, [new DateOnly(2020, 2, 15), new DateOnly(2020, 5, 15)]);

        // Assert
        curve.Select(x => x.Value).ShouldBe([1.0, 1.0 + (0.2 - 0.1) / 2]);
    }

    private static AcceptedCompany Company(string ticker, params (DateOnly Date, double Close)[] prices) =>
        new(ticker, [TestDecision.Passing() with { PublicationDate = new DateOnly(2019, 11, 15) }],
            new PriceSeries(prices.Select(x => new PricePoint(x.Date, x.Close))));
}
