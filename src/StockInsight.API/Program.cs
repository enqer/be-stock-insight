using System.Text.Json;
using System.Text.Json.Serialization;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Scalar.AspNetCore;
using StockInsight.API.OpenApi;
using StockInsight.Features;
using StockInsight.Infrastructure;
using StockInsight.Infrastructure.Persistence;
using StockInsight.Infrastructure.Seeds;
using StockInsight.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();

builder.Services.AddFeatures();
builder.Services.AddHangfireServer();
builder.Services.AddProblemDetails();
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Validate(x => !string.IsNullOrEmpty(x.Authority), "missing Keycloak realm address in 'Authentication:Schemes:Bearer:Authority'")
    .ValidateOnStart();
builder.Services.AddAuthorization();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddOpenApi(options =>
{
    options.CreateSchemaReferenceId = type =>
        type.Type is { IsNested: true, DeclaringType: { } slice }
            ? $"{slice.Name}{type.Type.Name}"
            : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
    options.AddDocumentTransformer<KeycloakSecuritySchemeTransformer>();
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

await app.ApplyMigrationsAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .AddPreferredSecuritySchemes(KeycloakSecuritySchemeTransformer.SchemeName)
        .AddAuthorizationCodeFlow(KeycloakSecuritySchemeTransformer.SchemeName, flow =>
        {
            flow.ClientId = "fe-stock-insight";
            flow.Pkce = Pkce.Sha256;
            flow.SelectedScopes = ["openid", "profile", "email"];
        }));
    await app.SeedDevelopmentDataAsync();
    app.UseHangfireDashboard("/hangfire");
}

app.Services.GetRequiredService<IRecurringJobManager>().ScheduleFeatureJobs(app.Configuration);

app.MapDefaultEndpoints();
app.MapGroup("").RequireAuthorization().MapFeatures();

app.Run();
