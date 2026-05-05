using FluentAssertions;
using Gateway.API.Controllers;
using Gateway.API.DTOs;
using Gateway.API.Services;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using Shared.Common.Security;

namespace Evently.UnitTests.Gateway;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _mockAuthService;
    private readonly Mock<IJwksService> _mockJwksService;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _mockAuthService = new Mock<IAuthService>();
        _mockJwksService = new Mock<IJwksService>();
        _controller = new AuthController(_mockAuthService.Object, _mockJwksService.Object);
    }

    [Fact]
    public async Task Login_ReturnsOk_WhenServiceSucceeds()
    {
        var request = new LoginRequest { Email = "test@test.com", Password = "password123" };
        var expectedResponse = Shared.Common.Models.ApiResponse<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = "test-token",
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = Guid.NewGuid(),
                Email = "test@test.com",
                Name = "Test User",
                Role = "User"
            }
        });

        _mockAuthService.Setup(s => s.LoginAsync(It.IsAny<LoginRequest>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.Login(request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<Shared.Common.Models.ApiResponse<AuthResponseDto>>().Subject;
        response.Success.Should().BeTrue();
        response.Data.Token.Should().Be("test-token");
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenServiceFails()
    {
        var request = new LoginRequest { Email = "test@test.com", Password = "wrongpassword" };
        var expectedResponse = Shared.Common.Models.ApiResponse<AuthResponseDto>.Fail("Invalid email or password");

        _mockAuthService.Setup(s => s.LoginAsync(It.IsAny<LoginRequest>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.Login(request);

        var unauthorizedResult = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        var response = unauthorizedResult.Value.Should().BeOfType<Shared.Common.Models.ApiResponse<AuthResponseDto>>().Subject;
        response.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Register_ReturnsOk_WhenUserCreated()
    {
        var request = new RegisterRequest { Name = "New User", Email = "newuser@test.com", Password = "password123" };
        var expectedResponse = Shared.Common.Models.ApiResponse<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = "new-token",
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = Guid.NewGuid(),
                Email = "newuser@test.com",
                Name = "New User",
                Role = "User"
            }
        });

        _mockAuthService.Setup(s => s.RegisterAsync(It.IsAny<RegisterRequest>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.Register(request);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<Shared.Common.Models.ApiResponse<AuthResponseDto>>().Subject;
        response.Success.Should().BeTrue();
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenDuplicate()
    {
        var request = new RegisterRequest { Name = "Existing User", Email = "existing@test.com", Password = "password123" };
        var expectedResponse = Shared.Common.Models.ApiResponse<AuthResponseDto>.Fail("User with this email already exists");

        _mockAuthService.Setup(s => s.RegisterAsync(It.IsAny<RegisterRequest>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.Register(request);

        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var response = badRequestResult.Value.Should().BeOfType<Shared.Common.Models.ApiResponse<AuthResponseDto>>().Subject;
        response.Success.Should().BeFalse();
    }
}