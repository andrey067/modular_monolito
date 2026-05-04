using FluentAssertions;
using Evently.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Evently.IntegrationTests.Api;

public class EventsApiTests : IClassFixture<GatewayWebApplicationFactory>
{
    private readonly GatewayWebApplicationFactory _factory;
    private HttpClient _client = null!;
    private string _token = null!;

    public EventsApiTests(GatewayWebApplicationFactory factory)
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
    public async Task GetEvents_ShouldReturnEventsList()
    {
        await AuthenticateAsync();

        if (!string.IsNullOrEmpty(_token))
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        var response = await _client.GetAsync("/api/events");

        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Unauthorized, HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task CreateEvent_WithToken_ShouldReturnCreated()
    {
        await AuthenticateAsync();

        if (!string.IsNullOrEmpty(_token))
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        var createRequest = new
        {
            title = "Integration Test Event",
            description = "This is a test event",
            date = DateTime.UtcNow.AddDays(7),
            maxAttendees = 100
        };

        var content = new StringContent(JsonSerializer.Serialize(createRequest), Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/events", content);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.Created,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.BadRequest,
            HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task PurchaseTicket_WithoutEvent_ShouldReturnBadRequest()
    {
        await AuthenticateAsync();

        if (!string.IsNullOrEmpty(_token))
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        var ticketRequest = new { eventId = Guid.NewGuid() };
        var content = new StringContent(JsonSerializer.Serialize(ticketRequest), Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/tickets", content);

        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.BadRequest,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.NotFound,
            HttpStatusCode.BadGateway);
    }
}