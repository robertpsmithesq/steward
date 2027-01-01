using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;
using Steward.Api.Administration;
using Steward.Api.Authentication;
using Steward.Api.Hosting;
using Steward.Api.OpenApi;
using Steward.Application;
using Steward.Infrastructure;

if (args.Length > 0 && args[0] == "admin")
{
    var adminBuilder = Host.CreateApplicationBuilder();

    adminBuilder.Services.AddApplication();

    var adminConnectionString = adminBuilder.Configuration
        .GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Database connection string is not configured.");

    adminBuilder.Services.AddInfrastructure(
        adminConnectionString);

    using var host = adminBuilder.Build();

    await AdministrativeCommands.ExecuteAsync(
        args,
        host.Services,
        adminBuilder.Configuration);

    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is not configured.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddStewardReverseProxy(
    builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<OAuthSecuritySchemeTransformer>();
    options.AddOperationTransformer<AuthorizationOperationTransformer>();
});
builder.Services.AddProblemDetails();

builder.Services.AddStewardAuthentication(
    builder.Environment,
    builder.Configuration);

builder.Services.AddStewardDataProtection(
    builder.Environment,
    builder.Configuration);

var app = builder.Build();

app.UseStewardReverseProxy();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    await DevelopmentClientSeeder.SeedAsync(app.Services);

    await DevelopmentUserSeeder.SeedAsync(
        app.Services, app.Configuration);

    app.MapOpenApi();

    app.MapScalarApiReference(options => options
        .AddPreferredSecuritySchemes("OAuth2")
        .AddAuthorizationCodeFlow("OAuth2", flow =>
        {
            flow.ClientId = "steward-dev";
            flow.Pkce = Pkce.Sha256;
            flow.SelectedScopes =
            [
                "openid",
                "offline_access",
                "steward_api"
            ];
        }));
}

app.MapControllers();
app.MapRazorPages();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();

public partial class Program
{
}
