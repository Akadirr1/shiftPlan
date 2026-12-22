using System.Net;

namespace ShiftPlan.Tests;

public sealed class CorsTests(AuthWebApplicationFactory factory) : IClassFixture<AuthWebApplicationFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task Preflight_WebAppOnSameComputer_IsAllowed()
    {
        var response = await SendPreflightAsync("http://localhost:8081");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("http://localhost:8081", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Preflight_AnotherWebsite_IsNotAllowed()
    {
        var response = await SendPreflightAsync("https://example.com");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private Task<HttpResponseMessage> SendPreflightAsync(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");
        return client.SendAsync(request);
    }
}
