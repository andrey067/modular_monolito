using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Data;

namespace Evently.IntegrationTests.Fixtures;

/// <summary>
/// Spins up the Gateway with <c>EVENTLY_INTEGRATION_TEST=1</c> so Program uses
/// EF InMemory for auth (compatible with the auth seed that the tests rely on).
/// </summary>
public class GatewayWebApplicationFactory : WebApplicationFactory<Program>
{
    private static readonly string AuthDbName = $"EventlyAuth_{Guid.NewGuid():N}";

    static GatewayWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("EVENTLY_INTEGRATION_TEST", "1");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable("EVENTLY_INTEGRATION_TEST", "1");

        builder.ConfigureServices(services =>
        {
            RemoveDbContextRegistrations(services);

            // InMemory for Auth: keeps the original auth-seed compatible path
            services.AddDbContext<AuthDbContext>(o => o.UseInMemoryDatabase(AuthDbName));
            // Users and Events contexts not needed in the integration test auth path
            // (tests use the real Users/Events services via HTTP, not in-process)
        });
    }

    private static void RemoveDbContextRegistrations(IServiceCollection services)
    {
        var toRemove = services
            .Where(s => s.ServiceType == typeof(DbContextOptions) ||
                        s.ServiceType == typeof(DbContextOptions<>))
            .ToList();

        foreach (var d in toRemove)
            services.Remove(d);
    }
}
