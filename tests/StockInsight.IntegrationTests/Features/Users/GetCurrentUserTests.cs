using Microsoft.EntityFrameworkCore;
using StockInsight.Features.Users.GetCurrentUser;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Features.Users;

public sealed class GetCurrentUserTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_SaveUserFromToken_When_UserCallsForFirstTime()
    {
        // Arrange
        var user = TestUser.Unique();

        // Act
        var response = await GetCurrentUserAsync(user);

        // Assert
        response.ShouldBe(new GetCurrentUser.Response(user.Id, user.UserName, user.Email));
        await using var dbContext = CreateDbContext();
        var saved = await dbContext.Users.SingleAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        saved.UserName.ShouldBe(user.UserName);
        saved.Email.ShouldBe(user.Email);
    }

    [Fact]
    public async Task Should_UpdateExistingUser_When_EmailChangedInIdentityProvider()
    {
        // Arrange
        var user = TestUser.Unique();
        await GetCurrentUserAsync(user);
        var changed = user with { Email = $"changed-{user.Email}" };

        // Act
        var response = await GetCurrentUserAsync(changed);

        // Assert
        response.Email.ShouldBe(changed.Email);
        await using var dbContext = CreateDbContext();
        var saved = await dbContext.Users.Where(x => x.Id == user.Id).ToListAsync(TestContext.Current.CancellationToken);
        saved.ShouldHaveSingleItem().Email.ShouldBe(changed.Email);
    }

    private async Task<GetCurrentUser.Response> GetCurrentUserAsync(TestUser user)
    {
        using var client = CreateClient(user);
        var response = await client.GetFromJsonAsync<GetCurrentUser.Response>("/me", ApiJson, TestContext.Current.CancellationToken);
        return response.ShouldNotBeNull();
    }
}
