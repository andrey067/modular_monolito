using System.Text;
using Events.API.Application.Commands;
using Events.API.DTOs;
using Events.API.Messaging;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Shared.Common.Security;
using Shared.Infrastructure.Data;
using Shared.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);

var dotEnvPath = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(dotEnvPath))
    DotNetEnv.Env.Load(dotEnvPath);

// Set URLs from environment
var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://+:5003";
builder.WebHost.UseUrls(urls);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Database (shared EventlyDb, schema events)
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<EventsDbContext>(options =>
    options.UseSqlServer(
        defaultConnection,
        sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "events")));

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateEventCommand).Assembly));

// RabbitMQ
builder.Services.AddSingleton<IMessagePublisher>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    return new RabbitMQPublisher(
        config["RabbitMQ:HostName"] ?? "localhost",
        config["RabbitMQ:UserName"] ?? "guest",
        config["RabbitMQ:Password"] ?? "guest"
    );
});

// JWT Configuration
var jwtSettings = builder.Configuration.GetSection("Jwt");
var securityKey = jwtSettings["SecurityKey"] ?? throw new InvalidOperationException("Jwt:SecurityKey is required");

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

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Events API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// RabbitMQ Consumer Background Service
var rabbitHost = builder.Configuration["RabbitMQ:HostName"] ?? "localhost";
var consumer = new RabbitMQConsumer(rabbitHost, "guest", "guest");

consumer.Subscribe<TicketPurchasedMessage>("ticket_purchased", async message =>
{
    Console.WriteLine($"Ticket purchased: {message.TicketId} for event: {message.EventId}");
});

consumer.Subscribe<AttendanceRegisteredMessage>("attendance_registered", async message =>
{
    Console.WriteLine($"Attendance registered: {message.AttendanceId} for event: {message.EventId}");
});

// Apply EF migrations (seed runs on Gateway)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
    await context.Database.MigrateAsync();
}

app.Run();

public partial class Program { }

public record TicketPurchasedMessage(Guid TicketId, Guid EventId, Guid UserId);
public record AttendanceRegisteredMessage(Guid AttendanceId, Guid EventId, Guid UserId);