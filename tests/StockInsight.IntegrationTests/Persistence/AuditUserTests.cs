using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockInsight.Domain.Aggregates.Portfolios;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Features.Common.Users;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Persistence.Interceptors;
using StockInsight.IntegrationTests.Infrastructure;

namespace StockInsight.IntegrationTests.Persistence;

public sealed class AuditUserTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    [Fact]
    public async Task Should_RecordRequestUserInAuditColumns_When_AuthenticatedRequestSaves()
    {
        // Arrange
        var user = User.Create(Guid.NewGuid(), "audytor", null, DateTimeOffset.UtcNow);
        await SeedAsync(dbContext => dbContext.Users.Add(user));
        var portfolio = Portfolio.Create("Audyt użytkownika", user.Id);
        await using var scope = _factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(IdentityClaims.Subject, user.Id.ToString())], "Bearer")),
        };
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Act
        dbContext.Portfolios.Add(portfolio);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        await using var readContext = CreateDbContext();
        var saved = await readContext.Portfolios.SingleAsync(x => x.Id == portfolio.Id, TestContext.Current.CancellationToken);
        saved.CreatedById.ShouldBe(user.Id);
        saved.UpdatedById.ShouldBe(user.Id);
    }

    [Fact]
    public async Task Should_ReadButRefuseToSave_When_RequestIsNotAuthenticated()
    {
        // Arrange
        var owner = User.Create(Guid.NewGuid(), "właściciel", null, DateTimeOffset.UtcNow);
        await SeedAsync(dbContext => dbContext.Users.Add(owner));
        await using var scope = _factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Act
        var ownerIsVisible = await dbContext.Users.AnyAsync(x => x.Id == owner.Id, TestContext.Current.CancellationToken);
        dbContext.Portfolios.Add(Portfolio.Create("Bez logowania", owner.Id));
        var save = () => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        ownerIsVisible.ShouldBeTrue();
        await Should.ThrowAsync<InvalidOperationException>(save);
    }

    [Fact]
    public async Task Should_RejectAuditUser_When_UserIsNotInDatabase()
    {
        // Arrange
        var owner = User.Create(Guid.NewGuid(), "właściciel", null, DateTimeOffset.UtcNow);
        await SeedAsync(dbContext => dbContext.Users.Add(owner));
        var unknownUserId = Guid.NewGuid();
        await using var dbContext = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_factory.ConnectionString)
            .AddInterceptors(new AuditableInterceptor(TimeProvider.System, () => unknownUserId))
            .Options);
        dbContext.Portfolios.Add(Portfolio.Create("Bez użytkownika w audycie", owner.Id));

        // Act
        var act = () => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        var exception = await Should.ThrowAsync<DbUpdateException>(act);
        exception.InnerException.ShouldNotBeNull().Message.ShouldContain("fk_portfolios_users_created_by_id");
    }
}
