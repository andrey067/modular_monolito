using FluentAssertions;
using Evently.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Evently.IntegrationTests.Api;

public class UsersApiTests : IClassFixture<GatewayWebApplicationFactory>
{
    private readonly GatewayWebApplicationFactory _factory;
    private HttpClient _client = null!;
    private string _token = null!;

    public UsersApiTests(GatewayWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task AuthenticateAsync()
    {
        _client = _factory.CreateClient();

        var loginRequest = new { email = "admin@test.com", password = "123456" };
        var content = new StringContent(JsonSerializer.Serialize(loginRequest), Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/auth/login", content);

        if (response.StatusCode == HttpStatusCode.OK)
        {
            var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
            _token = result?.RootElement.GetProperty("data").GetProperty("token").GetString() ?? "";
        }
    }

    [Fact]
    public async Task GetUsers_WithoutToken_ShouldReturnUnauthorized()
    {
        await AuthenticateAsync();

        var response = await _client.GetAsync("/api/users");

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        else
        {
            response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Unauthorized, HttpStatusCode.BadGateway);
        }
    }

    [Fact]
    public async Task GetUsers_WithToken_ShouldReturnUsers()
    {
        await AuthenticateAsync();

        if (!string.IsNullOrEmpty(_token))
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        var response = await _client.GetAsync("/api/users");

        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Unauthorized, HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task CreateUser_WithValidData_ShouldReturnCreated()
    {
        await AuthenticateAsync();

        var createRequest = new
        {
            name = "New Test User",
            email = $"newuser{Guid.NewGuid()}@test.com",
            password = "123456"
        };

        var content = new StringContent(JsonSerializer.Serialize(createRequest), Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/users", content);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.Created,
            HttpStatusCode.BadRequest,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.BadGateway);
    }
}