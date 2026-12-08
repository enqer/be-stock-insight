using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using StockInsight.Features.Common.Users;

namespace StockInsight.IntegrationTests.Infrastructure;

public static class TestJwt
{
    public const string Issuer = "https://issuer.test.localhost/realms/stockinsight";
    public const string ApiAudience = "stockinsight-api";

    public static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    public static string Create(TestUser user, string audience) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            Subject = new ClaimsIdentity(
            [
                new Claim(IdentityClaims.Subject, user.Id.ToString()),
                new Claim(IdentityClaims.UserName, user.UserName),
                new Claim(IdentityClaims.Email, user.Email),
            ]),
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
        });
}
