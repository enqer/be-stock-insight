namespace StockInsight.IntegrationTests.Infrastructure;

[CollectionDefinition(nameof(SystemPortfolioJobCollection))]
public sealed class SystemPortfolioJobCollection : ICollectionFixture<IntegrationTestWebAppFactory>;
