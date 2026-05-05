using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Gateway.API.Data;
using Gateway.API.Services;
using Shared.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Gateway.Configuration;
using Gateway.Middleware;
using Serilog;
using Shared.Common.Security;

var builder = WebApplication.CreateBuilder(args);

// Load .env from application root only (consistent for tests vs dotnet run); unqualified Load() follows cwd.
var dotEnvPath = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(dotEnvPath))
    DotNetEnv.Env.Load(dotEnvPath);

// Set URLs from environment
var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://+:5000";
builder.WebHost.UseUrls(urls);

// Ocelot configuration from ocelot.json (must be added before AddOcelot)
builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddOcelot();

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");

// Auth only: integration tests use InMemory for auth seed compatibility.
// Users and Events contexts are only registered in normal (non-test) mode.
var integrationTestMode = Environment.GetEnvironmentVariable("EVENTLY_INTEGRATION_TEST") == "1";
if (integrationTestMode)
{
    var integrationAuthDbName = $"EventlyAuth_{Guid.NewGuid():N}";
    builder.Services.AddDbContext<AuthDbContext>(o => o.UseInMemoryDatabase(integrationAuthDbName));
}
else
{
    builder.Services.AddDbContext<AuthDbContext>(o =>
        o.UseSqlServer(
            defaultConnection,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "auth")));

    builder.Services.AddDbContext<UsersDbContext>(o =>
        o.UseSqlServer(
            defaultConnection,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "users")));

    builder.Services.AddDbContext<EventsDbContext>(o =>
        o.UseSqlServer(
            defaultConnection,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "events")));
}

// Auth services
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthServiceImpl>();

// JWT Configuration
var jwtSettings = builder.Configuration.GetSection("Jwt");
var securityKey = jwtSettings["SecurityKey"] ?? throw new InvalidOperationException("Jwt:SecurityKey is required");

builder.Services.AddSingleton<IJwtService>(new JwtService(
    securityKey,
    jwtSettings["Issuer"] ?? "Gateway",
    jwtSettings["Audience"] ?? "Evently",
    jwtSettings.GetValue<int>("ExpirationMinutes", 60)
));
builder.Services.AddSingleton<IJwksService>(new JwksService(securityKey));

// Reverse proxy - only for microservices, NOT for auth endpoints
builder.Services.AddOcelot();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(JwtKeyMaterial.DeriveSymmetricKeyBytes(securityKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Evently Gateway API", Version = "v1" });
});

builder.Services.AddSingleton<IGatewayRouteConfig, GatewayRouteConfig>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var auth = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

    if (integrationTestMode)
    {
        await auth.Database.EnsureCreatedAsync();
    }
    else
    {
        var users = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        var events = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
        await auth.Database.MigrateAsync();
        await users.Database.MigrateAsync();
        await events.Database.MigrateAsync();
        await DbSeeder.SeedUsersDirectoryAsync(users);
        await DbSeeder.SeedSampleEventsAsync(events);
    }

    await DbSeeder.SeedAsync(auth);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<JwtMiddleware>();

app.MapControllers();

app.MapGet("/", () => "Evently Gateway API");

app.Run();

public partial class Program { }