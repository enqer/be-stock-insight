using System.Net;
using Microsoft.Extensions.Options;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Authentication;

public sealed class AuthenticationTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    [Fact]
    public async Task Should_ReturnUnauthorized_When_RequestHasNoToken()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/currencies", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Should_ReturnUnauthorized_When_TokenIsIssuedForAnotherAudience()
    {
        // Arrange
        using var client = CreateClient(TestUser.Unique(), audience: "account");

        // Act
        using var response = await client.GetAsync("/me", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public void Should_RefuseToStart_When_KeycloakRealmAddressIsMissing()
    {
        // Arrange
        using var factoryWithoutRealm = _factory.WithWebHostBuilder(x => x.UseSetting("Authentication:Schemes:Bearer:Authority", string.Empty));

        // Act
        var act = () => factoryWithoutRealm.CreateClient();

        // Assert
        Should.Throw<OptionsValidationException>(act).Message.ShouldContain("Authentication:Schemes:Bearer:Authority");
    }
}
