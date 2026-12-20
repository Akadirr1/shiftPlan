using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ShiftPlan.Tests;

public sealed class DutyAndPlanningRuleApiTests : IClassFixture<AuthWebApplicationFactory>
{
    private readonly HttpClient client;

    public DutyAndPlanningRuleApiTests(AuthWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task DutiesAndPlanningRules_EmployeeToken_Return403Forbidden()
    {
        var employeeToken = await LoginAndGetTokenAsync("G001", AuthWebApplicationFactory.EmployeePassword);

        using var getDutiesRequest = CreateAuthorizedRequest(HttpMethod.Get, "/api/duties", employeeToken);
        var getDutiesResponse = await client.SendAsync(getDutiesRequest);

        Assert.Equal(HttpStatusCode.Forbidden, getDutiesResponse.StatusCode);
        using (var dutiesError = await ReadJsonDocumentAsync(getDutiesResponse))
        {
            Assert.Equal("FORBIDDEN", dutiesError.RootElement.GetProperty("code").GetString());
        }

        using var updateRulesRequest = CreateAuthorizedRequest(
            HttpMethod.Put,
            "/api/planning-rules",
            employeeToken,
            new
            {
                periodStart = "2026-12-14",
                periodEnd = "2027-01-11",
                weeklyTargetHours = 45,
                weeklyMaxHours = 48
            });
        var updateRulesResponse = await client.SendAsync(updateRulesRequest);

        Assert.Equal(HttpStatusCode.Forbidden, updateRulesResponse.StatusCode);
        using (var rulesError = await ReadJsonDocumentAsync(updateRulesResponse))
        {
            Assert.Equal("FORBIDDEN", rulesError.RootElement.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task DutiesAndPlanningRules_MissingToken_Return401Unauthorized()
    {
        var dutiesResponse = await client.GetAsync("/api/duties");
        Assert.Equal(HttpStatusCode.Unauthorized, dutiesResponse.StatusCode);

        var rulesResponse = await client.GetAsync("/api/planning-rules");
        Assert.Equal(HttpStatusCode.Unauthorized, rulesResponse.StatusCode);
    }

    [Fact]
    public async Task GetDuties_ManagerToken_ReturnsSeededDutyA()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var request = CreateAuthorizedRequest(HttpMethod.Get, "/api/duties", managerToken);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var duties = document.RootElement.EnumerateArray().ToList();
        Assert.Contains(
            duties,
            duty => duty.GetProperty("code").GetString() == "A"
                && duty.GetProperty("name").GetString() == "Giriş kontrol");
    }

    [Fact]
    public async Task CreateDuty_ValidPayload_Returns201AndAppearsInList()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var createRequest = CreateAuthorizedRequest(
            HttpMethod.Post,
            "/api/duties",
            managerToken,
            new { code = "B", name = "Devriye" });
        var createResponse = await client.SendAsync(createRequest);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using (var createdDocument = await ReadJsonDocumentAsync(createResponse))
        {
            Assert.Equal("B", createdDocument.RootElement.GetProperty("code").GetString());
            Assert.Equal("Devriye", createdDocument.RootElement.GetProperty("name").GetString());
        }

        using var listRequest = CreateAuthorizedRequest(HttpMethod.Get, "/api/duties", managerToken);
        var listResponse = await client.SendAsync(listRequest);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listDocument = await ReadJsonDocumentAsync(listResponse);
        var duties = listDocument.RootElement.EnumerateArray().ToList();
        Assert.Contains(
            duties,
            duty => duty.GetProperty("code").GetString() == "B"
                && duty.GetProperty("name").GetString() == "Devriye");
    }

    [Fact]
    public async Task CreateDuty_DuplicateCode_Returns409CodeExists()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var firstRequest = CreateAuthorizedRequest(
            HttpMethod.Post,
            "/api/duties",
            managerToken,
            new { code = "C", name = "Kamera izleme" });
        var firstResponse = await client.SendAsync(firstRequest);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        using var secondRequest = CreateAuthorizedRequest(
            HttpMethod.Post,
            "/api/duties",
            managerToken,
            new { code = "C", name = "Başka görev" });
        var secondResponse = await client.SendAsync(secondRequest);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        using var errorDocument = await ReadJsonDocumentAsync(secondResponse);
        var root = errorDocument.RootElement;
        Assert.Equal("CODE_EXISTS", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("fields").GetProperty("code").GetString()));
    }

    [Fact]
    public async Task CreateDuty_EmptyCode_Returns400ValidationWithCodeField()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var request = CreateAuthorizedRequest(
            HttpMethod.Post,
            "/api/duties",
            managerToken,
            new { code = "", name = "Danışma" });
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var errorDocument = await ReadJsonDocumentAsync(response);
        var root = errorDocument.RootElement;
        Assert.Equal("VALIDATION", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("fields").GetProperty("code").GetString()));
    }

    [Fact]
    public async Task PlanningRules_Lifecycle_Returns404ThenSavesUpdatesAndClearsWeeklyMaxHours()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var initialGetRequest = CreateAuthorizedRequest(HttpMethod.Get, "/api/planning-rules", managerToken);
        var initialGetResponse = await client.SendAsync(initialGetRequest);
        Assert.Equal(HttpStatusCode.NotFound, initialGetResponse.StatusCode);

        using var firstUpdateRequest = CreateAuthorizedRequest(
            HttpMethod.Put,
            "/api/planning-rules",
            managerToken,
            new
            {
                periodStart = "2026-12-14",
                periodEnd = "2027-01-11",
                weeklyTargetHours = 45,
                weeklyMaxHours = 48
            });
        var firstUpdateResponse = await client.SendAsync(firstUpdateRequest);
        Assert.Equal(HttpStatusCode.OK, firstUpdateResponse.StatusCode);

        using (var firstUpdateDocument = await ReadJsonDocumentAsync(firstUpdateResponse))
        {
            AssertPlanningRule(firstUpdateDocument.RootElement, "2026-12-14", "2027-01-11", 45, 48);
        }

        using var secondGetRequest = CreateAuthorizedRequest(HttpMethod.Get, "/api/planning-rules", managerToken);
        var secondGetResponse = await client.SendAsync(secondGetRequest);
        Assert.Equal(HttpStatusCode.OK, secondGetResponse.StatusCode);

        using (var secondGetDocument = await ReadJsonDocumentAsync(secondGetResponse))
        {
            AssertPlanningRule(secondGetDocument.RootElement, "2026-12-14", "2027-01-11", 45, 48);
        }

        using var clearMaxUpdateRequest = CreateAuthorizedRequest(
            HttpMethod.Put,
            "/api/planning-rules",
            managerToken,
            new
            {
                periodStart = "2026-12-14",
                periodEnd = "2027-01-11",
                weeklyTargetHours = 45,
                weeklyMaxHours = (int?)null
            });
        var clearMaxUpdateResponse = await client.SendAsync(clearMaxUpdateRequest);
        Assert.Equal(HttpStatusCode.OK, clearMaxUpdateResponse.StatusCode);

        using (var clearMaxUpdateDocument = await ReadJsonDocumentAsync(clearMaxUpdateResponse))
        {
            AssertPlanningRule(clearMaxUpdateDocument.RootElement, "2026-12-14", "2027-01-11", 45, null);
        }

        using var finalGetRequest = CreateAuthorizedRequest(HttpMethod.Get, "/api/planning-rules", managerToken);
        var finalGetResponse = await client.SendAsync(finalGetRequest);
        Assert.Equal(HttpStatusCode.OK, finalGetResponse.StatusCode);

        using var finalGetDocument = await ReadJsonDocumentAsync(finalGetResponse);
        AssertPlanningRule(finalGetDocument.RootElement, "2026-12-14", "2027-01-11", 45, null);
    }

    [Fact]
    public async Task UpdatePlanningRules_PeriodEndBeforePeriodStart_Returns400WithPeriodEndField()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var request = CreateAuthorizedRequest(
            HttpMethod.Put,
            "/api/planning-rules",
            managerToken,
            new
            {
                periodStart = "2027-01-11",
                periodEnd = "2026-12-14",
                weeklyTargetHours = 45,
                weeklyMaxHours = 48
            });
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var errorDocument = await ReadJsonDocumentAsync(response);
        var root = errorDocument.RootElement;
        Assert.Equal("VALIDATION", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("fields").GetProperty("periodEnd").GetString()));
    }

    [Fact]
    public async Task UpdatePlanningRules_ZeroWeeklyTargetHours_Returns400Validation()
    {
        var managerToken = await LoginAndGetTokenAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

        using var request = CreateAuthorizedRequest(
            HttpMethod.Put,
            "/api/planning-rules",
            managerToken,
            new
            {
                periodStart = "2026-12-14",
                periodEnd = "2027-01-11",
                weeklyTargetHours = 0,
                weeklyMaxHours = 48
            });
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var errorDocument = await ReadJsonDocumentAsync(response);
        Assert.Equal("VALIDATION", errorDocument.RootElement.GetProperty("code").GetString());
    }

    private async Task<string> LoginAndGetTokenAsync(string code, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { code, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var token = document.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token;
    }

    private static HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string path,
        string token,
        object? payload = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        return request;
    }

    private static async Task<JsonDocument> ReadJsonDocumentAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var stream = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }

    private static void AssertPlanningRule(
        JsonElement root,
        string expectedPeriodStart,
        string expectedPeriodEnd,
        int expectedWeeklyTargetHours,
        int? expectedWeeklyMaxHours)
    {
        Assert.Equal(expectedPeriodStart, root.GetProperty("periodStart").GetString());
        Assert.Equal(expectedPeriodEnd, root.GetProperty("periodEnd").GetString());
        Assert.Equal(expectedWeeklyTargetHours, root.GetProperty("weeklyTargetHours").GetInt32());

        var weeklyMaxHoursElement = root.GetProperty("weeklyMaxHours");
        if (expectedWeeklyMaxHours is null)
        {
            Assert.Equal(JsonValueKind.Null, weeklyMaxHoursElement.ValueKind);
        }
        else
        {
            Assert.Equal(expectedWeeklyMaxHours.Value, weeklyMaxHoursElement.GetInt32());
        }
    }
}
