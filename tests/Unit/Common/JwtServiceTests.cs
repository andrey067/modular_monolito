using FluentAssertions;
using Shared.Common.Security;
using Xunit;

namespace Evently.UnitTests.Common;

public class JwtServiceTests
{
    private readonly JwtService _jwtService;
    private readonly string _securityKey = "TestSecretKey12345678901234567890123456789012345678901234567890";
    private readonly string _issuer = "TestIssuer";
    private readonly string _audience = "TestAudience";

    public JwtServiceTests()
    {
        _jwtService = new JwtService(_securityKey, _issuer, _audience, 60);
    }

    [Fact]
    public void GenerateToken_ShouldReturnValidJwt()
    {
        var userId = Guid.NewGuid();
        var email = "test@test.com";
        var name = "Test User";

        var token = _jwtService.GenerateToken(userId, email, name);

        token.Should().NotBeNullOrEmpty();
        token.Split('.').Should().HaveCount(3);
    }

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnPrincipal()
    {
        var userId = Guid.NewGuid();
        var email = "test@test.com";
        var name = "Test User";
        var token = _jwtService.GenerateToken(userId, email, name);

        var principal = _jwtService.ValidateToken(token);

        principal.Should().NotBeNull();
        principal!.FindFirst("email")?.Value.Should().Be(email);
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ShouldReturnNull()
    {
        var principal = _jwtService.ValidateToken("invalid.token.here");

        principal.Should().BeNull();
    }

    [Fact]
    public void GenerateToken_WithRoles_ShouldIncludeRolesInToken()
    {
        var userId = Guid.NewGuid();
        var roles = new[] { "Admin", "User" };

        var token = _jwtService.GenerateToken(userId, "test@test.com", "Test", roles);

        var principal = _jwtService.ValidateToken(token);
        principal!.IsInRole("Admin").Should().BeTrue();
        principal!.IsInRole("User").Should().BeTrue();
    }
}

public class JwksServiceTests
{
    private readonly JwksService _jwksService;
    private readonly string _securityKey = "TestSecretKey12345678901234567890123456789012345678901234567890";

    public JwksServiceTests()
    {
        _jwksService = new JwksService(_securityKey);
    }

    [Fact]
    public void GetJwks_ShouldReturnValidJwks()
    {
        var jwks = _jwksService.GetJwks();

        jwks.Should().NotBeNull();
        jwks.Keys.Should().NotBeEmpty();
    }

    [Fact]
    public void GetSigningKey_ShouldReturnSymmetricSecurityKey()
    {
        var key = _jwksService.GetSigningKey();

        key.Should().BeOfType<Microsoft.IdentityModel.Tokens.SymmetricSecurityKey>();
    }
}