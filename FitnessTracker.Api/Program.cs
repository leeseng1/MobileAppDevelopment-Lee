using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FitnessTracker.Api.Auth;
using FitnessTracker.Api.Database;
using FitnessTracker.Api.Repositories;
using FitnessTracker.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---- Settings (secrets come from User Secrets / environment variables, never from appsettings.json) ----
var dataSource = builder.Configuration["DataSource"] ?? "Json";
var authSettings = builder.Configuration.GetSection("Auth").Get<AuthSettings>() ?? new AuthSettings();
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

StartupChecks.RequireSecrets(authSettings, jwtSettings);

builder.Services.Configure<AuthSettings>(builder.Configuration.GetSection("Auth"));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

builder.Services
    .AddControllers(options =>
    {
        // Validation error keys use JSON names (activityType, not ActivityType).
        options.ModelMetadataDetailsProviders.Add(
            new SystemTextJsonValidationMetadataProvider(JsonNamingPolicy.CamelCase));
    })
    .AddJsonOptions(options =>
    {
        // Enums travel as "Low"/"High" instead of 0/2.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// ---- Data source switch: one interface (IWorkoutRepository), two implementations ----
if (dataSource.Equals("Json", StringComparison.OrdinalIgnoreCase))
{
    // Singleton: the repository owns the file lock.
    builder.Services.AddSingleton<IWorkoutRepository, JsonWorkoutRepository>();
}
else if (dataSource.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "DataSource is SqlServer but ConnectionStrings:DefaultConnection is not set. " +
            "Set it with User Secrets (see README); it contains the SQL password, so it never goes in Git.");
    }

    builder.Services.AddDbContext<FitnessDbContext>(options => options.UseSqlServer(connectionString));
    builder.Services.AddScoped<IWorkoutRepository, SqlWorkoutRepository>();
}
else
{
    throw new InvalidOperationException($"Unknown DataSource '{dataSource}'. Use 'Json' or 'SqlServer'.");
}

builder.Services.AddScoped<IWorkoutService, WorkoutService>();

// ---- JWT authentication: login issues tokens, writes require one, reads stay public ----
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<CredentialValidator>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.Write, policy =>
    {
        if (authSettings.Enabled)
        {
            policy.RequireAuthenticatedUser();
        }
        else
        {
            // Authentication switched off in appsettings.json: the same [Authorize] attributes let everyone through.
            policy.RequireAssertion(_ => true);
        }
    });
});

var app = builder.Build();

// ---- Startup log lines (nothing sensitive is logged) ----
app.Logger.LogInformation("Data source: {DataSource}", dataSource);
app.Logger.LogInformation(
    "Authentication: {AuthState}",
    authSettings.Enabled ? "ON (POST, PUT and DELETE require a valid JWT; GET is public)" : "OFF");

if (!authSettings.Enabled)
{
    app.Logger.LogWarning("Authentication is OFF: anyone can create, update and delete workouts.");
}

if (dataSource.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    await DatabaseStartup.MigrateAsync(app.Services, app.Logger);
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets the integration tests (FitnessTracker.Api.Tests) start this API in memory with WebApplicationFactory<Program>.
public partial class Program { }
