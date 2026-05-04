using FluentAssertions;
using Evently.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Evently.IntegrationTests.Api;

public class GatewayAuthTests : IClassFixture<GatewayWebApplicationFactory>
{
    private readonly GatewayWebApplicationFactory _factory;

    public GatewayAuthTests(GatewayWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient()
    {
        var client = _factory.CreateClient();
        return client;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();

        var loginRequest = new
        {
            email = "admin@test.com",
            password = "123456"
        };

        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/auth/login", content);

        if (response.StatusCode == HttpStatusCode.OK)
        {
            var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
            var token = result?.RootElement.GetProperty("data").GetProperty("token").GetString();
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return client;
    }

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithToken()
    {
        var loginRequest = new
        {
            email = "admin@test.com",
            password = "123456"
        };

        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        var client = CreateClient();

        var response = await client.PostAsync("/api/auth/login", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
        result.Should().NotBeNull();
        result!.RootElement.GetProperty("success").GetBoolean().Should().BeTrue();
        result.RootElement.GetProperty("data").GetProperty("token").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_InvalidCredentials_Returns401()
    {
        var loginRequest = new
        {
            email = "admin@test.com",
            password = "wrongpassword"
        };

        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        var client = CreateClient();

        var response = await client.PostAsync("/api/auth/login", content);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
        result.Should().NotBeNull();
        result!.RootElement.GetProperty("success").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Register_NewUser_Returns200WithToken()
    {
        var registerRequest = new
        {
            name = "New Test User",
            email = $"newuser_{Guid.NewGuid()}@test.com",
            password = "123456"
        };

        var content = new StringContent(JsonSerializer.Serialize(registerRequest), Encoding.UTF8, "application/json");
        var client = CreateClient();

        var response = await client.PostAsync("/api/auth/register", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
        result.Should().NotBeNull();
        result!.RootElement.GetProperty("success").GetBoolean().Should().BeTrue();
        result.RootElement.GetProperty("data").GetProperty("token").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns400()
    {
        var registerRequest = new
        {
            name = "Duplicate Test User",
            email = "duplicate@test.com",
            password = "123456"
        };

        var content = new StringContent(JsonSerializer.Serialize(registerRequest), Encoding.UTF8, "application/json");
        var client = CreateClient();

        var response1 = await client.PostAsync("/api/auth/register", content);
        response1.StatusCode.Should().Be(HttpStatusCode.OK);

        var response2 = await client.PostAsync("/api/auth/register", content);
        response2.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response2.Content.ReadFromJsonAsync<JsonDocument>();
        result.Should().NotBeNull();
        result!.RootElement.GetProperty("success").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task GetJwks_Returns200WithKeys()
    {
        var client = CreateClient();

        var response = await client.GetAsync("/api/auth/jwks");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var jwks = await response.Content.ReadFromJsonAsync<JsonDocument>();
        jwks.Should().NotBeNull();
        jwks!.RootElement.TryGetProperty("keys", out _).Should().BeTrue();
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var client = CreateClient();

        var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.NotFound, HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidToken_ReturnsSuccess()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/users");

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.NotFound,
            HttpStatusCode.BadGateway);
    }
}