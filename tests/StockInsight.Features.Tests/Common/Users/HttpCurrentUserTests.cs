using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using StockInsight.Domain.Aggregates.Users;
using StockInsight.Features.Common.Users;

namespace StockInsight.Features.Tests.Common.Users;

public sealed class HttpCurrentUserTests
{
    private static HttpCurrentUser CurrentUser(HttpContext? httpContext) =>
        new(new HttpContextAccessor { HttpContext = httpContext });

    private static DefaultHttpContext AuthenticatedRequest(params Claim[] claims) =>
        new() { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) };

    [Fact]
    public void Should_ReturnTokenSubject_When_RequestIsAuthenticated()
    {
        // Arrange
        var subject = Guid.NewGuid();
        var currentUser = CurrentUser(AuthenticatedRequest(new Claim(IdentityClaims.Subject, subject.ToString())));

        // Act
        var id = currentUser.Id;

        // Assert
        id.ShouldBe(subject);
    }

    [Fact]
    public void Should_ReturnSystemUser_When_ThereIsNoRequest()
    {
        // Arrange
        var currentUser = CurrentUser(null);

        // Act
        var id = currentUser.Id;

        // Assert
        id.ShouldBe(User.SystemId);
    }

    [Fact]
    public void Should_Throw_When_RequestIsNotAuthenticated()
    {
        // Arrange
        var currentUser = CurrentUser(new DefaultHttpContext());

        // Act
        var act = () => { _ = currentUser.Id; };

        // Assert
        Should.Throw<InvalidOperationException>(act);
    }

    [Fact]
    public void Should_Throw_When_AuthenticatedRequestHasNoSubject()
    {
        // Arrange
        var currentUser = CurrentUser(AuthenticatedRequest(new Claim(IdentityClaims.UserName, "anna")));

        // Act
        var act = () => { _ = currentUser.Id; };

        // Assert
        Should.Throw<InvalidOperationException>(act);
    }
}
