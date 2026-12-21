using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public sealed class EmployeeAndAvailabilityApiTests : IClassFixture<AuthWebApplicationFactory>
{
    private const string NewEmployeePassword = "ilk-parola";

    private readonly AuthWebApplicationFactory factory;
    private readonly HttpClient client;

    public EmployeeAndAvailabilityApiTests(AuthWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateEmployee_ValidPayload_AppearsInListAndCanLoginWithoutLeakingPassword()
    {
        var managerToken = await LoginManagerAsync();

        using var response = await SendAsync(HttpMethod.Post, "/api/employees", managerToken, EmployeeBody("G101"));
        var responseText = await response.Content.ReadAsStringAsync();
        var created = await ReadAsync(response, HttpStatusCode.Created);

        Assert.DoesNotContain("password", responseText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("argon2", responseText, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("G101", created.GetProperty("code").GetString());
        Assert.Equal("Employee", created.GetProperty("role").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());
        Assert.Equal("2026-12-20", created.GetProperty("cycleStart").GetString());
        Assert.Equal(["A"], DutyCodes(created));

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/employees", managerToken);
        var listText = await listResponse.Content.ReadAsStringAsync();
        var employees = await ReadAsync(listResponse, HttpStatusCode.OK);
        Assert.DoesNotContain("password", listText, StringComparison.OrdinalIgnoreCase);
        var listed = employees.EnumerateArray().Single(employee => employee.GetProperty("code").GetString() == "G101");
        Assert.Equal(["A"], DutyCodes(listed));

        await LoginAsync("G101", NewEmployeePassword);
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var savedHash = await context.Users.Where(user => user.Code == "G101").Select(user => user.PasswordHash).SingleAsync();
        Assert.StartsWith("$argon2id$", savedHash);
    }

    [Fact]
    public async Task CreateEmployee_DuplicateCode_Returns409AndDoesNotAddSecondRecord()
    {
        var managerToken = await LoginManagerAsync();
        await CreateEmployeeAsync(managerToken, "G102");

        using var response = await SendAsync(HttpMethod.Post, "/api/employees", managerToken, EmployeeBody(" G102 "));

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "CODE_EXISTS", "code");
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        Assert.Equal(1, await context.Users.CountAsync(user => user.Code == "G102"));
    }

    [Theory]
    [InlineData("", "Ece Yıldız", "ilk-parola", "Employee", "A", "code")]
    [InlineData("G103", "", "ilk-parola", "Employee", "A", "fullName")]
    [InlineData("G103", "Ece Yıldız", "yedi123", "Employee", "A", "password")]
    [InlineData("G103", "Ece Yıldız", "ilk-parola", null, "A", "role")]
    [InlineData("G103", "Ece Yıldız", "ilk-parola", "Employee", "Z", "duties")]
    public async Task CreateEmployee_InvalidPayload_Returns400AndDoesNotSave(
        string code, string fullName, string password, string? role, string duty, string expectedField)
    {
        var managerToken = await LoginManagerAsync();

        using var response = await SendAsync(HttpMethod.Post, "/api/employees", managerToken,
            new { code, fullName, password, role, duties = new[] { duty } });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION", expectedField);
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        Assert.False(await context.Users.AnyAsync(user => user.Code == "G103" || user.Code == ""));
    }

    [Fact]
    public async Task UpdateEmployee_ChangesFieldsReplacesDutiesAndDeactivates()
    {
        var managerToken = await LoginManagerAsync();
        await CreateDutyAsync(managerToken, "U");
        var employeeId = await CreateEmployeeAsync(managerToken, "G104");

        using var response = await SendAsync(HttpMethod.Put, $"/api/employees/{employeeId}", managerToken,
            new { fullName = "Yeni Ad", isActive = false, duties = new[] { "U" }, cycleStart = (string?)null });
        var updated = await ReadAsync(response, HttpStatusCode.OK);

        Assert.Equal("Yeni Ad", updated.GetProperty("fullName").GetString());
        Assert.False(updated.GetProperty("isActive").GetBoolean());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("cycleStart").ValueKind);
        using var listResponse = await SendAsync(HttpMethod.Get, "/api/employees", managerToken);
        var employees = await ReadAsync(listResponse, HttpStatusCode.OK);
        var listed = employees.EnumerateArray().Single(employee => employee.GetProperty("id").GetInt32() == employeeId);
        Assert.Equal(["U"], DutyCodes(listed));
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { code = "G104", password = NewEmployeePassword });
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateEmployee_UnknownIdOrMissingActive_ReturnsError()
    {
        var managerToken = await LoginManagerAsync();

        using var unknown = await SendAsync(HttpMethod.Put, "/api/employees/999999", managerToken,
            new { fullName = "Yok", isActive = true, duties = Array.Empty<string>() });
        await AssertErrorAsync(unknown, HttpStatusCode.NotFound, "NOT_FOUND");

        using var missingActive = await SendAsync(HttpMethod.Put, "/api/employees/999999", managerToken,
            new { fullName = "Yok", duties = Array.Empty<string>() });
        await AssertErrorAsync(missingActive, HttpStatusCode.BadRequest, "VALIDATION", "isActive");
    }

    [Fact]
    public async Task Endpoints_WrongRoleOrMissingToken_AreRejected()
    {
        var managerToken = await LoginManagerAsync();
        var employeeToken = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);

        using var employeeList = await SendAsync(HttpMethod.Get, "/api/employees", employeeToken);
        await AssertErrorAsync(employeeList, HttpStatusCode.Forbidden, "FORBIDDEN");
        using var employeeCreate = await SendAsync(HttpMethod.Post, "/api/employees", employeeToken, EmployeeBody("G105"));
        await AssertErrorAsync(employeeCreate, HttpStatusCode.Forbidden, "FORBIDDEN");
        using var otherAvailability = await SendAsync(HttpMethod.Get, "/api/employees/1/availability?from=2026-12-21&to=2026-12-28", employeeToken);
        await AssertErrorAsync(otherAvailability, HttpStatusCode.Forbidden, "FORBIDDEN");
        using var managerAvailability = await SendAsync(HttpMethod.Get, "/api/me/availability?from=2026-12-21&to=2026-12-28", managerToken);
        await AssertErrorAsync(managerAvailability, HttpStatusCode.Forbidden, "FORBIDDEN");
        using var withoutToken = await client.GetAsync("/api/employees");
        await AssertErrorAsync(withoutToken, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
    }

    [Fact]
    public async Task MyAvailability_CreateListDelete_RoundTrips()
    {
        var managerToken = await LoginManagerAsync();
        await CreateEmployeeAsync(managerToken, "G106");
        var token = await LoginAsync("G106", NewEmployeePassword);

        var created = await AddAvailabilityAsync(token, "2026-12-21T08:00:00", "2026-12-21T20:00:00");
        Assert.Equal("2026-12-21T08:00:00", created.GetProperty("start").GetString());
        await AddAvailabilityAsync(token, "2026-12-28T00:00:00", "2026-12-28T08:00:00");

        var listed = Assert.Single(await GetMyAvailabilityAsync(token));
        Assert.Equal(created.GetProperty("id").GetInt32(), listed.GetProperty("id").GetInt32());
        Assert.Equal("2026-12-21T20:00:00", listed.GetProperty("end").GetString());

        using var deleteResponse = await SendAsync(
            HttpMethod.Delete, $"/api/me/availability/{created.GetProperty("id").GetInt32()}", token);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Empty(await GetMyAvailabilityAsync(token));
    }

    [Fact]
    public async Task MyAvailability_DeletingAnotherEmployeesRecord_Returns404AndKeepsIt()
    {
        var managerToken = await LoginManagerAsync();
        await CreateEmployeeAsync(managerToken, "G107");
        await CreateEmployeeAsync(managerToken, "G108");
        var ownerToken = await LoginAsync("G107", NewEmployeePassword);
        var otherToken = await LoginAsync("G108", NewEmployeePassword);
        var created = await AddAvailabilityAsync(ownerToken, "2026-12-21T08:00:00", "2026-12-21T20:00:00");

        using var response = await SendAsync(
            HttpMethod.Delete, $"/api/me/availability/{created.GetProperty("id").GetInt32()}", otherToken);

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Single(await GetMyAvailabilityAsync(ownerToken));
        Assert.Empty(await GetMyAvailabilityAsync(otherToken));
    }

    [Fact]
    public async Task MyAvailability_Overlap_Returns409ButTouchingRangesAreAccepted()
    {
        var managerToken = await LoginManagerAsync();
        await CreateEmployeeAsync(managerToken, "G109");
        var token = await LoginAsync("G109", NewEmployeePassword);
        await AddAvailabilityAsync(token, "2026-12-21T08:00:00", "2026-12-21T20:00:00");

        using var overlap = await SendAsync(HttpMethod.Post, "/api/me/availability", token,
            new { start = "2026-12-21T19:00:00", end = "2026-12-21T23:00:00" });
        await AssertErrorAsync(overlap, HttpStatusCode.Conflict, "AVAILABILITY_OVERLAP");

        await AddAvailabilityAsync(token, "2026-12-21T20:00:00", "2026-12-22T08:00:00");
        Assert.Equal(2, (await GetMyAvailabilityAsync(token)).Count);
    }

    [Theory]
    [InlineData("2026-12-21T20:00:00", "2026-12-21T08:00:00", "end")]
    [InlineData("2026-12-21T08:00:00", "2026-12-21T08:00:00", "end")]
    [InlineData(null, "2026-12-21T08:00:00", "start")]
    [InlineData("2026-12-21T08:00:00", null, "end")]
    [InlineData("2026-12-21T08:00:00Z", "2026-12-21T20:00:00", "start")]
    [InlineData("2026-12-21T08:00:00", "2026-12-21T20:00:00+03:00", "end")]
    public async Task MyAvailability_InvalidRange_Returns400AndDoesNotSave(string? start, string? end, string expectedField)
    {
        var token = await LoginAsync("G002", AuthWebApplicationFactory.EmployeePassword);

        using var response = await SendAsync(HttpMethod.Post, "/api/me/availability", token, new { start, end });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION", expectedField);
        Assert.Empty(await GetMyAvailabilityAsync(token));
    }

    [Theory]
    [InlineData("", "from")]
    [InlineData("?from=2026-12-21", "to")]
    [InlineData("?from=2026-12-28&to=2026-12-21", "to")]
    public async Task MyAvailability_InvalidPeriod_Returns400(string query, string expectedField)
    {
        var token = await LoginAsync("G002", AuthWebApplicationFactory.EmployeePassword);

        using var response = await SendAsync(HttpMethod.Get, "/api/me/availability" + query, token);

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION", expectedField);
    }

    [Fact]
    public async Task EmployeeAvailability_ReturnsOnlyApprovedLeavesInPeriod()
    {
        var managerToken = await LoginManagerAsync();
        var employeeId = await CreateEmployeeAsync(managerToken, "G110");
        var token = await LoginAsync("G110", NewEmployeePassword);
        await AddAvailabilityAsync(token, "2026-12-21T08:00:00", "2026-12-21T20:00:00");
        await AddLeaveAsync(employeeId, RequestStatus.Approved, new DateTime(2026, 12, 24), new DateTime(2026, 12, 25));
        await AddLeaveAsync(employeeId, RequestStatus.Pending, new DateTime(2026, 12, 25), new DateTime(2026, 12, 26));
        await AddLeaveAsync(employeeId, RequestStatus.Rejected, new DateTime(2026, 12, 26), new DateTime(2026, 12, 27));
        await AddLeaveAsync(employeeId, RequestStatus.Approved, new DateTime(2026, 12, 28), new DateTime(2026, 12, 29));

        using var response = await SendAsync(
            HttpMethod.Get, $"/api/employees/{employeeId}/availability?from=2026-12-21&to=2026-12-28", managerToken);
        var result = await ReadAsync(response, HttpStatusCode.OK);

        Assert.Single(result.GetProperty("availability").EnumerateArray());
        var leave = Assert.Single(result.GetProperty("approvedLeaves").EnumerateArray());
        Assert.Equal("2026-12-24T00:00:00", leave.GetProperty("start").GetString());
        using var unknown = await SendAsync(
            HttpMethod.Get, "/api/employees/999999/availability?from=2026-12-21&to=2026-12-28", managerToken);
        await AssertErrorAsync(unknown, HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Assignment_UsesRealAvailabilityLeaveAndDuties()
    {
        var managerToken = await LoginManagerAsync();
        await CreateDutyAsync(managerToken, "K");
        var employeeId = await CreateEmployeeAsync(managerToken, "G111");
        var token = await LoginAsync("G111", NewEmployeePassword);
        using var draftResponse = await SendAsync(HttpMethod.Post, "/api/weeks/2027-02-01/draft", managerToken);
        await ReadAsync(draftResponse, HttpStatusCode.Created);
        var mondayShiftId = await CreateShiftAsync(managerToken, "2027-02-01");
        var tuesdayShiftId = await CreateShiftAsync(managerToken, "2027-02-02");

        await AssertAssignmentRejectedAsync(managerToken, mondayShiftId, employeeId, "A", "NO_AVAILABILITY_RECORD");

        await AddAvailabilityAsync(token, "2027-02-01T08:00:00", "2027-02-01T20:00:00");
        await AssertAssignmentRejectedAsync(managerToken, tuesdayShiftId, employeeId, "A", "NOT_AVAILABLE");
        await AssertAssignmentRejectedAsync(managerToken, mondayShiftId, employeeId, "K", "MISSING_SKILL");

        using var assigned = await SendAsync(HttpMethod.Post, $"/api/shifts/{mondayShiftId}/assignments", managerToken,
            new { employeeId, duty = "A" });
        await ReadAsync(assigned, HttpStatusCode.Created);

        // SRS FR-03: gün boyu müsait olsa da vardiyanın ortasındaki onaylı izin atamayı engeller.
        await AddAvailabilityAsync(token, "2027-02-02T08:00:00", "2027-02-02T20:00:00");
        await AddLeaveAsync(employeeId, RequestStatus.Approved, new DateTime(2027, 2, 2, 14, 0, 0), new DateTime(2027, 2, 2, 16, 0, 0));
        await AssertAssignmentRejectedAsync(managerToken, tuesdayShiftId, employeeId, "A", "ON_LEAVE");
    }

    private static object EmployeeBody(string code) => new
    {
        code,
        fullName = "Ece Yıldız",
        password = NewEmployeePassword,
        role = "Employee",
        duties = new[] { "A" },
        cycleStart = "2026-12-20"
    };

    private static string[] DutyCodes(JsonElement employee) =>
        employee.GetProperty("duties").EnumerateArray().Select(duty => duty.GetString()!).ToArray();

    private async Task<int> CreateEmployeeAsync(string managerToken, string code)
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/employees", managerToken, EmployeeBody(code));
        var created = await ReadAsync(response, HttpStatusCode.Created);
        return created.GetProperty("id").GetInt32();
    }

    private async Task CreateDutyAsync(string managerToken, string code)
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/duties", managerToken, new { code, name = "Ek görev" });
        await ReadAsync(response, HttpStatusCode.Created);
    }

    private async Task<int> CreateShiftAsync(string managerToken, string date)
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/weeks/2027-02-01/shifts", managerToken, new
        {
            start = $"{date}T08:00:00",
            end = $"{date}T20:00:00",
            shiftType = "Day",
            requirements = new[] { new { duty = "A", required = 1 }, new { duty = "K", required = 1 } }
        });
        var shift = await ReadAsync(response, HttpStatusCode.Created);
        return shift.GetProperty("id").GetInt32();
    }

    private async Task AssertAssignmentRejectedAsync(string managerToken, int shiftId, int employeeId, string duty, string reason)
    {
        using var response = await SendAsync(HttpMethod.Post, $"/api/shifts/{shiftId}/assignments", managerToken, new { employeeId, duty });
        var error = await AssertErrorAsync(response, HttpStatusCode.Conflict, "RULE_VIOLATION");
        var actualReason = Assert.Single(error.GetProperty("reasons").EnumerateArray());
        Assert.Equal(reason, actualReason.GetProperty("code").GetString());
    }

    private async Task<JsonElement> AddAvailabilityAsync(string token, string start, string end)
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/me/availability", token, new { start, end });
        return await ReadAsync(response, HttpStatusCode.Created);
    }

    private async Task<List<JsonElement>> GetMyAvailabilityAsync(string token)
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/me/availability?from=2026-12-21&to=2026-12-28", token);
        var availabilities = await ReadAsync(response, HttpStatusCode.OK);
        return availabilities.EnumerateArray().ToList();
    }

    private async Task AddLeaveAsync(int employeeId, RequestStatus status, DateTime start, DateTime end)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        context.Requests.Add(new Request
        {
            UserId = employeeId,
            Type = RequestType.Leave,
            Status = status,
            CreatedAt = DateTime.UtcNow,
            Start = start,
            End = end
        });
        await context.SaveChangesAsync();
    }

    private Task<string> LoginManagerAsync() => LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

    private async Task<string> LoginAsync(string code, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { code, password });
        var login = await ReadAsync(response, HttpStatusCode.OK);
        return login.GetProperty("token").GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string token, object? payload = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Beklenen: {expected}; gelen: {response.StatusCode}; gövde: {body}");
        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }

    private static async Task<JsonElement> AssertErrorAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode,
        string? expectedField = null)
    {
        var error = await ReadAsync(response, expectedStatus);
        Assert.Equal(expectedCode, error.GetProperty("code").GetString());
        if (expectedField is not null)
        {
            Assert.True(error.GetProperty("fields").TryGetProperty(expectedField, out _), $"Alan bulunamadı: {expectedField}; gövde: {error}");
        }

        return error;
    }
}
