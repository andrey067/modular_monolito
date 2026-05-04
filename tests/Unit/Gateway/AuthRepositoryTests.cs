using FluentAssertions;
using Shared.Domain.Entities;
using Shared.Infrastructure.Data;
using Gateway.API.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Evently.UnitTests.Gateway;

public class AuthRepositoryTests : IDisposable
{
    private readonly AuthDbContext _context;
    private readonly AuthRepository _repository;

    public AuthRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;

        _context = new AuthDbContext(options);
        _repository = new AuthRepository(_context);
    }

    [Fact]
    public async Task GetByEmail_ReturnsUser_WhenExists()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "Test User",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByEmailAsync("test@example.com");

        result.Should().NotBeNull();
        result!.Email.Should().Be("test@example.com");
        result.Name.Should().Be("Test User");
    }

    [Fact]
    public async Task GetByEmail_ReturnsNull_WhenNotExists()
    {
        var result = await _repository.GetByEmailAsync("nonexistent@example.com");

        result.Should().BeNull();
    }

    [Fact]
    public async Task Create_PersistsUser()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "New User",
            Email = "newuser@example.com",
            PasswordHash = "hashedpassword",
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        var result = await _repository.CreateAsync(user);

        result.Should().NotBeNull();
        result.Email.Should().Be("newuser@example.com");

        var savedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "newuser@example.com");
        savedUser.Should().NotBeNull();
        savedUser!.Name.Should().Be("New User");
    }

    [Fact]
    public async Task GetById_ReturnsUser_WhenExists()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Name = "ID Test User",
            Email = "idtest@example.com",
            PasswordHash = "hashedpassword",
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByIdAsync(userId);

        result.Should().NotBeNull();
        result!.Id.Should().Be(userId);
    }

    [Fact]
    public async Task GetById_ReturnsNull_WhenNotExists()
    {
        var result = await _repository.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}