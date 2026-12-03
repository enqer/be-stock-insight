using StockInsight.Domain.Algorithm.Calculations.Inputs.Market;
using StockInsight.Domain.Algorithm.Calculations.Inputs.Market.Models;
using StockInsight.Domain.Algorithm.Calculations.Metrics.CostOfCapital;

namespace StockInsight.Domain.Tests.Algorithm.Calculations.Metrics.CostOfCapital;

public sealed class BetaTests
{
    [Fact]
    public void Should_KeepDebtInCostOfEquity_When_UnleveringAtWindowAndReleveringAtCurrentLeverage()
    {
        // Arrange
        const double levered = 1.2;

        // Act
        var sameLeverage = Beta.Relever(Beta.Unlever(levered, 1.0), 1.0);
        var asymmetric = Beta.Relever(Beta.Unlever(levered, 0.2), 1.0);

        // Assert
        sameLeverage.ShouldBe(levered, 1e-12);
        asymmetric.ShouldBeGreaterThan(levered);
    }

    [Theory]
    [InlineData(0.01, Beta.Floor)]
    [InlineData(10.0, Beta.Ceiling)]
    public void Should_ClipUnleveredBetaToBand(double levered, double expected)
    {
        // Act
        var result = Beta.Unlever(levered, 0);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void Should_RecoverBetaAndIgnorePricesAfterDecisionDate_When_Regressing()
    {
        // Arrange
        var index = new List<PricePoint>();
        var company = new List<PricePoint>();
        var indexClose = 100.0;
        var companyClose = 100.0;
        for (var month = 0; month < 60; month++)
        {
            var date = new DateOnly(2015, 1, 28).AddMonths(month);
            var indexReturn = month % 3 == 0 ? 0.04 : month % 3 == 1 ? -0.02 : 0.01;
            indexClose *= 1 + indexReturn;
            companyClose *= month < 48 ? 1 + 1.5 * indexReturn : 0.5;
            index.Add(new PricePoint(date, indexClose));
            company.Add(new PricePoint(date, companyClose));
        }

        var asOf = new DateOnly(2015, 1, 28).AddMonths(47);

        // Act
        var result = Beta.Regression(new PriceSeries(company), new PriceSeries(index), asOf);

        // Assert
        result!.Value.ShouldBe(1.5, 1e-9);
    }

    [Fact]
    public void Should_ReturnNoRegressionBeta_When_HistoryIsTooShort()
    {
        // Arrange
        var company = new PriceSeries([new PricePoint(new DateOnly(2020, 1, 31), 10)]);
        var index = new PriceSeries([new PricePoint(new DateOnly(2020, 1, 31), 100)]);

        // Act
        var result = Beta.Regression(company, index, new DateOnly(2020, 6, 30));

        // Assert
        result.ShouldBeNull();
    }
}
