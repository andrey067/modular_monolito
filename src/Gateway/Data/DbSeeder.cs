using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure.Data;

namespace Gateway.API.Data;

public static class DbSeeder
{
    /// <summary>Seeds <c>auth.Users</c> (login/credentials).</summary>
    public static async Task SeedAsync(AuthDbContext context)
    {
        if (await context.Users.AnyAsync())
            return;

        var users = new List<User>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Name = "Admin User",
                Email = "admin@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Name = "Test User",
                Email = "user@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                Role = "User",
                CreatedAt = DateTime.UtcNow
            }
        };

        await context.Users.AddRangeAsync(users);
        await context.SaveChangesAsync();
    }

    /// <summary>Seeds <c>users.Users</c> (same identities as auth for local/demo).</summary>
    public static async Task SeedUsersDirectoryAsync(UsersDbContext context)
    {
        if (await context.Users.AnyAsync())
            return;

        var users = new List<User>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Name = "Admin User",
                Email = "admin@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Name = "Test User",
                Email = "user@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                Role = "User",
                CreatedAt = DateTime.UtcNow
            }
        };

        await context.Users.AddRangeAsync(users);
        await context.SaveChangesAsync();
    }

    /// <summary>Optional sample row in <c>events.Events</c>.</summary>
    public static async Task SeedSampleEventsAsync(EventsDbContext context)
    {
        if (await context.Events.AnyAsync())
            return;

        var adminId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        await context.Events.AddAsync(new Event
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Title = "Sample Event",
            Description = "Seeded for local development.",
            Date = DateTime.UtcNow.AddDays(30),
            CreatedByUserId = adminId,
            MaxAttendees = 100,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }
}