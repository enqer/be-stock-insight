namespace StockInsight.IntegrationTests.Infrastructure;

[CollectionDefinition(nameof(ModelPortfolioCollection))]
public sealed class ModelPortfolioCollection : ICollectionFixture<IntegrationTestWebAppFactory>;
