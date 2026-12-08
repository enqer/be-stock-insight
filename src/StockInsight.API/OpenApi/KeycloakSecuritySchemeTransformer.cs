using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace StockInsight.API.OpenApi;

internal sealed class KeycloakSecuritySchemeTransformer(IOptionsMonitor<JwtBearerOptions> jwtBearerOptions) : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Keycloak";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var realm = jwtBearerOptions.Get(JwtBearerDefaults.AuthenticationScheme).Authority;
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri($"{realm}/protocol/openid-connect/auth"),
                    TokenUrl = new Uri($"{realm}/protocol/openid-connect/token"),
                    Scopes = new Dictionary<string, string> { ["openid"] = "OpenID", ["profile"] = "Profile", ["email"] = "E-mail" },
                },
            },
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(SchemeName, document)] = [] }];
        return Task.CompletedTask;
    }
}
