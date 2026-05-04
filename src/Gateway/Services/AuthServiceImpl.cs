using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using Gateway.API.DTOs;
using Shared.Domain.Entities;
using Shared.Common.Models;
using Shared.Common.Security;

namespace Gateway.API.Services;

public interface IAuthService
{
    Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequest request);
    Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterRequest request);
}

public class AuthServiceImpl : IAuthService
{
    private readonly IAuthRepository _authRepository;
    private readonly IJwtService _jwtService;

    public AuthServiceImpl(
        IAuthRepository authRepository,
        IJwtService jwtService)
    {
        _authRepository = authRepository;
        _jwtService = jwtService;
    }

    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginRequest request)
    {
        var user = await _authRepository.GetByEmailAsync(request.Email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return ApiResponse<AuthResponseDto>.Fail("Invalid email or password");
        }

        var token = _jwtService.GenerateToken(user.Id, user.Email, user.Name, new[] { user.Role });

        return ApiResponse<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = token,
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Role = user.Role
            }
        });
    }

    public async Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterRequest request)
    {
        var existing = await _authRepository.GetByEmailAsync(request.Email);

        if (existing != null)
        {
            return ApiResponse<AuthResponseDto>.Fail("User with this email already exists");
        }

        var user = new User
        {
            Name = request.Name,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        await _authRepository.CreateAsync(user);

        var token = _jwtService.GenerateToken(user.Id, user.Email, user.Name, new[] { user.Role });

        return ApiResponse<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = token,
            ExpiresIn = 3600,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                Role = user.Role
            }
        });
    }
}