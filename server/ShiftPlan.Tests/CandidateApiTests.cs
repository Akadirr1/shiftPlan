using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public sealed class CandidateApiTests : IClassFixture<AuthWebApplicationFactory>, IDisposable
{
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private string? managerToken;

    public CandidateApiTests(AuthWebApplicationFactory factory)
    {
        this.factory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmployeeAvailabilityReader>();
            services.AddScoped<IEmployeeAvailabilityReader, FakeEmployeeAvailabilityReader>();
        }));
        client = this.factory.CreateClient();
    }

    [Fact]
    public async Task Candidates_DifferentPlannedHours_OrdersFewerHoursFirstWithPeriodTotals()
    {
        var periodStart = PeriodStart(0);
        await SetPlanningRuleAsync(periodStart);
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002");

        for (var weekOffset = 0; weekOffset < 3; weekOffset++)
        {
            var week = periodStart.AddDays(weekOffset * 7);
            await CreateDraftAsync(week);
            for (var day = 0; day < 3; day++)
            {
                var shift = await CreateShiftAsync(week, required: 2, start: At(week, day, 8), end: At(week, day, 20));
                await AssignAsync(shift, "G001");
                await AssignAsync(shift, "G002");
            }

            await PublishAsync(week);
        }

        var lastWeek = periodStart.AddDays(21);
        await CreateDraftAsync(lastWeek);

        var sharedShift = await CreateShiftAsync(lastWeek, required: 2, start: At(lastWeek, 0, 8), end: At(lastWeek, 0, 20));
        await AssignAsync(sharedShift, "G001");
        await AssignAsync(sharedShift, "G002");

        var extraShift = await CreateShiftAsync(lastWeek, required: 1, start: At(lastWeek, 1, 8), end: At(lastWeek, 1, 20));
        await AssignAsync(extraShift, "G001");

        var targetShift = await CreateShiftAsync(lastWeek, required: 1, start: At(lastWeek, 3, 8), end: At(lastWeek, 3, 20));
        await PublishAsync(lastWeek, acknowledgeGaps: true);

        var targetShiftId = await FindPublishedShiftIdAsync(lastWeek, targetShift.GetProperty("shiftKey").GetGuid());
        var result = await JsonAsync(HttpMethod.Get, $"/api/shifts/{targetShiftId}/candidates?duty=A");
        var candidates = result.GetProperty("candidates").EnumerateArray().ToList();

        var lowerHoursIndex = FindEmployeeIndex(candidates, "G002");
        var higherHoursIndex = FindEmployeeIndex(candidates, "G001");
        Assert.True(lowerHoursIndex >= 0, "G002 aday listesinde bulunamadı.");
        Assert.True(higherHoursIndex >= 0, "G001 aday listesinde bulunamadı.");
        Assert.True(lowerHoursIndex < higherHoursIndex, "Daha az planlanmış saati olan aday önce gelmeliydi.");

        var lowerHoursCandidate = candidates[lowerHoursIndex];
        Assert.Equal(await UserIdAsync("G002"), lowerHoursCandidate.GetProperty("employeeId").GetInt32());
        Assert.Equal("Emre Çelik", lowerHoursCandidate.GetProperty("fullName").GetString());
        Assert.Equal(120d, lowerHoursCandidate.GetProperty("plannedHours").GetDouble());
        Assert.Equal(180d, lowerHoursCandidate.GetProperty("targetHours").GetDouble());
        Assert.Equal(60d, lowerHoursCandidate.GetProperty("remainingHours").GetDouble());
        Assert.Equal(0, lowerHoursCandidate.GetProperty("nightShifts").GetInt32());

        var higherHoursCandidate = candidates[higherHoursIndex];
        Assert.Equal(await UserIdAsync("G001"), higherHoursCandidate.GetProperty("employeeId").GetInt32());
        Assert.Equal("Deniz Kaya", higherHoursCandidate.GetProperty("fullName").GetString());
        Assert.Equal(132d, higherHoursCandidate.GetProperty("plannedHours").GetDouble());
        Assert.Equal(180d, higherHoursCandidate.GetProperty("targetHours").GetDouble());
        Assert.Equal(48d, higherHoursCandidate.GetProperty("remainingHours").GetDouble());
        Assert.Equal(0, higherHoursCandidate.GetProperty("nightShifts").GetInt32());
    }

    [Fact]
    public async Task Candidates_EqualPlannedHours_OrdersByNightShiftsThenEmployeeCode()
    {
        var periodStart = PeriodStart(1);
        await SetPlanningRuleAsync(periodStart);
        await PrepareEmployeeAsync("G001");
        // Kodu büyük olan çalışanı önce oluşturup sıralamanın kimlik değil kod sırasına göre çalıştığını doğruluyoruz.
        await PrepareEmployeeAsync("G004", fullName: "Selin Demir");
        await PrepareEmployeeAsync("G003", fullName: "Mert Aksoy");

        await CreateDraftAsync(periodStart);

        var sharedNightShift = await CreateShiftAsync(
            periodStart,
            required: 3,
            start: At(periodStart, 0, 20),
            end: At(periodStart, 1, 8));
        await AssignAsync(sharedNightShift, "G001");
        await AssignAsync(sharedNightShift, "G003");
        await AssignAsync(sharedNightShift, "G004");

        var secondNightShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 2, 20),
            end: At(periodStart, 3, 8));
        await AssignAsync(secondNightShift, "G001");

        var dayShift = await CreateShiftAsync(
            periodStart,
            required: 2,
            start: At(periodStart, 2, 8),
            end: At(periodStart, 2, 20));
        await AssignAsync(dayShift, "G003");
        await AssignAsync(dayShift, "G004");

        var targetShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 5, 8),
            end: At(periodStart, 5, 20));
        await PublishAsync(periodStart, acknowledgeGaps: true);

        var targetShiftId = await FindPublishedShiftIdAsync(periodStart, targetShift.GetProperty("shiftKey").GetGuid());
        var result = await JsonAsync(HttpMethod.Get, $"/api/shifts/{targetShiftId}/candidates?duty=A");
        var candidates = result.GetProperty("candidates").EnumerateArray().ToList();

        var firstIndex = FindEmployeeIndex(candidates, "G003");
        var secondIndex = FindEmployeeIndex(candidates, "G004");
        var thirdIndex = FindEmployeeIndex(candidates, "G001");
        Assert.True(firstIndex >= 0, "G003 aday listesinde bulunamadı.");
        Assert.True(secondIndex >= 0, "G004 aday listesinde bulunamadı.");
        Assert.True(thirdIndex >= 0, "G001 aday listesinde bulunamadı.");
        Assert.True(firstIndex < secondIndex, "Saat ve gece sayısı eşitken kodu küçük olan önce gelmeliydi.");
        Assert.True(secondIndex < thirdIndex, "Saatler eşitken gece vardiyası az olan önce gelmeliydi.");

        Assert.Equal(24d, candidates[firstIndex].GetProperty("plannedHours").GetDouble());
        Assert.Equal(1, candidates[firstIndex].GetProperty("nightShifts").GetInt32());
        Assert.Equal(24d, candidates[secondIndex].GetProperty("plannedHours").GetDouble());
        Assert.Equal(1, candidates[secondIndex].GetProperty("nightShifts").GetInt32());
        Assert.Equal(24d, candidates[thirdIndex].GetProperty("plannedHours").GetDouble());
        Assert.Equal(2, candidates[thirdIndex].GetProperty("nightShifts").GetInt32());
    }

    [Fact]
    public async Task Candidates_AssignedMissingSkillAndOverlap_FiltersAndExplainsExclusions()
    {
        var periodStart = PeriodStart(2);
        await SetPlanningRuleAsync(periodStart);
        await PrepareEmployeeAsync("G001", qualified: true);
        await PrepareEmployeeAsync("G002", qualified: false);
        await PrepareEmployeeAsync("G004", qualified: true, fullName: "Selin Demir");
        await PrepareEmployeeAsync("G003", qualified: true, fullName: "Mert Aksoy");

        await CreateDraftAsync(periodStart);

        var targetShift = await CreateShiftAsync(
            periodStart,
            required: 2,
            start: At(periodStart, 0, 8),
            end: At(periodStart, 0, 20));
        await AssignAsync(targetShift, "G001");

        var overlappingShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 0, 8),
            end: At(periodStart, 0, 20));
        await AssignAsync(overlappingShift, "G003");

        await PublishAsync(periodStart, acknowledgeGaps: true);

        var targetShiftId = await FindPublishedShiftIdAsync(periodStart, targetShift.GetProperty("shiftKey").GetGuid());
        var result = await JsonAsync(HttpMethod.Get, $"/api/shifts/{targetShiftId}/candidates?duty=A");
        var candidates = result.GetProperty("candidates").EnumerateArray().ToList();
        var excluded = result.GetProperty("excluded").EnumerateArray().ToList();

        Assert.Equal(-1, FindEmployeeIndex(candidates, "G001"));
        Assert.Equal(-1, FindEmployeeIndex(excluded, "G001"));

        Assert.Equal(-1, FindEmployeeIndex(candidates, "G002"));
        var missingSkillIndex = FindEmployeeIndex(excluded, "G002");
        Assert.True(missingSkillIndex >= 0, "Yetkin olmayan çalışan elenenlerde görünmeliydi.");
        var missingSkillReasons = excluded[missingSkillIndex].GetProperty("reasons").EnumerateArray().ToList();
        Assert.Contains(missingSkillReasons, reason =>
            reason.GetProperty("code").GetString() == "MISSING_SKILL"
            && !string.IsNullOrWhiteSpace(reason.GetProperty("message").GetString()));

        Assert.Equal(-1, FindEmployeeIndex(candidates, "G003"));
        var overlapIndex = FindEmployeeIndex(excluded, "G003");
        Assert.True(overlapIndex >= 0, "Çakışan vardiyası olan çalışan elenenlerde görünmeliydi.");
        var overlapReasons = excluded[overlapIndex].GetProperty("reasons").EnumerateArray().ToList();
        Assert.Contains(overlapReasons, reason =>
            reason.GetProperty("code").GetString() == "OVERLAP"
            && !string.IsNullOrWhiteSpace(reason.GetProperty("message").GetString()));

        Assert.True(FindEmployeeIndex(candidates, "G004") >= 0, "Uygun çalışan aday listesinde görünmeliydi.");
        Assert.Equal(-1, FindEmployeeIndex(excluded, "G004"));
    }

    [Fact]
    public async Task Candidates_DraftShiftMissingShiftUnknownDutyAndEmployeeRole_ReturnsExpectedResponses()
    {
        var periodStart = PeriodStart(3);
        await SetPlanningRuleAsync(periodStart);
        await EnsureDutyAsync("B", "Devriye");
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002");

        await CreateDraftAsync(periodStart);

        var assignedShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 0, 8),
            end: At(periodStart, 0, 20));
        await AssignAsync(assignedShift, "G001");

        var draftShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 1, 8),
            end: At(periodStart, 1, 20));
        var draftShiftId = draftShift.GetProperty("id").GetInt32();

        var result = await JsonAsync(HttpMethod.Get, $"/api/shifts/{draftShiftId}/candidates?duty=A");
        var candidates = result.GetProperty("candidates").EnumerateArray().ToList();
        var freeEmployeeIndex = FindEmployeeIndex(candidates, "G002");
        var scheduledEmployeeIndex = FindEmployeeIndex(candidates, "G001");
        Assert.True(freeEmployeeIndex >= 0, "G002 taslak vardiyada aday görünmeliydi.");
        Assert.True(scheduledEmployeeIndex >= 0, "G001 taslak vardiyada aday görünmeliydi.");
        Assert.True(freeEmployeeIndex < scheduledEmployeeIndex);
        Assert.Equal(0d, candidates[freeEmployeeIndex].GetProperty("plannedHours").GetDouble());
        Assert.Equal(12d, candidates[scheduledEmployeeIndex].GetProperty("plannedHours").GetDouble());

        await ErrorAsync(
            await SendAsync(HttpMethod.Get, "/api/shifts/999999/candidates?duty=A"),
            HttpStatusCode.NotFound,
            "NOT_FOUND");

        await ErrorAsync(
            await SendAsync(HttpMethod.Get, $"/api/shifts/{draftShiftId}/candidates?duty=B"),
            HttpStatusCode.BadRequest,
            "VALIDATION");

        var employeeToken = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);
        await ErrorAsync(
            await SendAsync(HttpMethod.Get, $"/api/shifts/{draftShiftId}/candidates?duty=A", token: employeeToken),
            HttpStatusCode.Forbidden,
            "FORBIDDEN");
    }

    [Fact]
    public async Task Backup_OpenRequirementInPublishedWeek_CreatesNewVersionAndClosesGap()
    {
        var periodStart = PeriodStart(4);
        await SetPlanningRuleAsync(periodStart);
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002");

        await CreateDraftAsync(periodStart);
        var shift = await CreateShiftAsync(
            periodStart,
            required: 2,
            start: At(periodStart, 0, 8),
            end: At(periodStart, 0, 20));
        await AssignAsync(shift, "G001");

        var firstPublication = await PublishAsync(periodStart, acknowledgeGaps: true);
        Assert.Equal(1, firstPublication.GetProperty("version").GetInt32());

        var shiftKey = shift.GetProperty("shiftKey").GetGuid();
        var backupResult = await JsonAsync(
            HttpMethod.Post,
            $"/api/weeks/{periodStart:yyyy-MM-dd}/backup",
            new { shiftKey, duty = "A", employeeId = await UserIdAsync("G002") });
        Assert.Equal(2, backupResult.GetProperty("version").GetInt32());
        Assert.Equal(0, backupResult.GetProperty("remainingOpen").GetInt32());

        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{periodStart:yyyy-MM-dd}/published");
        Assert.Equal("Published", published.GetProperty("status").GetString());
        Assert.Equal(2, published.GetProperty("version").GetInt32());
        Assert.Equal(0, published.GetProperty("totalOpen").GetInt32());

        var publishedShift = Assert.Single(published.GetProperty("shifts").EnumerateArray());
        Assert.Equal(shiftKey, publishedShift.GetProperty("shiftKey").GetGuid());
        var requirement = Assert.Single(publishedShift.GetProperty("requirements").EnumerateArray());
        Assert.Equal("A", requirement.GetProperty("duty").GetString());
        Assert.Equal(2, requirement.GetProperty("required").GetInt32());
        Assert.Equal(2, requirement.GetProperty("assigned").GetInt32());
        Assert.Equal(0, requirement.GetProperty("open").GetInt32());
        var assignedCodes = requirement.GetProperty("assignments")
            .EnumerateArray()
            .Select(assignment => assignment.GetProperty("employeeCode").GetString())
            .ToArray();
        Assert.Equal(new[] { "G001", "G002" }, assignedCodes);

        var versions = await JsonAsync(HttpMethod.Get, $"/api/weeks/{periodStart:yyyy-MM-dd}/versions");
        var versionNumbers = versions.EnumerateArray()
            .Select(version => version.GetProperty("version").GetInt32())
            .ToArray();
        Assert.Equal(new[] { 2, 1 }, versionNumbers);
    }

    [Fact]
    public async Task Backup_InvalidRequestsAndEmployeeRole_ReturnExpectedErrorsWithoutNewVersion()
    {
        var periodStart = PeriodStart(5);
        var unpublishedWeek = periodStart.AddDays(7);
        await SetPlanningRuleAsync(periodStart);
        await PrepareEmployeeAsync("G001", qualified: true);
        await PrepareEmployeeAsync("G002", qualified: false);
        await PrepareEmployeeAsync("G004", qualified: true, fullName: "Selin Demir");

        await CreateDraftAsync(periodStart);
        var fullShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 0, 8),
            end: At(periodStart, 0, 20));
        await AssignAsync(fullShift, "G001");

        var openShift = await CreateShiftAsync(
            periodStart,
            required: 1,
            start: At(periodStart, 1, 8),
            end: At(periodStart, 1, 20));
        await PublishAsync(periodStart, acknowledgeGaps: true);

        var fullShiftKey = fullShift.GetProperty("shiftKey").GetGuid();
        var openShiftKey = openShift.GetProperty("shiftKey").GetGuid();
        var qualifiedEmployeeId = await UserIdAsync("G004");
        var unqualifiedEmployeeId = await UserIdAsync("G002");

        await ErrorAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/weeks/{periodStart:yyyy-MM-dd}/backup",
                new { shiftKey = fullShiftKey, duty = "A", employeeId = qualifiedEmployeeId }),
            HttpStatusCode.Conflict,
            "REQUIREMENT_FULL");

        var ruleError = await ErrorAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/weeks/{periodStart:yyyy-MM-dd}/backup",
                new { shiftKey = openShiftKey, duty = "A", employeeId = unqualifiedEmployeeId }),
            HttpStatusCode.Conflict,
            "RULE_VIOLATION");
        Assert.Contains(
            ruleError.GetProperty("reasons").EnumerateArray(),
            reason => reason.GetProperty("code").GetString() == "MISSING_SKILL");

        var tuesday = periodStart.AddDays(1);
        await ErrorAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/weeks/{tuesday:yyyy-MM-dd}/backup",
                new { shiftKey = openShiftKey, duty = "A", employeeId = qualifiedEmployeeId }),
            HttpStatusCode.BadRequest,
            "VALIDATION");

        await ErrorAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/weeks/{unpublishedWeek:yyyy-MM-dd}/backup",
                new { shiftKey = openShiftKey, duty = "A", employeeId = qualifiedEmployeeId }),
            HttpStatusCode.NotFound,
            "NOT_FOUND");

        var employeeToken = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);
        await ErrorAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/weeks/{periodStart:yyyy-MM-dd}/backup",
                new { shiftKey = openShiftKey, duty = "A", employeeId = qualifiedEmployeeId },
                employeeToken),
            HttpStatusCode.Forbidden,
            "FORBIDDEN");

        var versions = await JsonAsync(HttpMethod.Get, $"/api/weeks/{periodStart:yyyy-MM-dd}/versions");
        var versionNumbers = versions.EnumerateArray()
            .Select(version => version.GetProperty("version").GetInt32())
            .ToArray();
        Assert.Equal(new[] { 1 }, versionNumbers);
    }

    private Task<JsonElement> SetPlanningRuleAsync(
        DateOnly periodStart,
        int weeks = 4,
        int weeklyTargetHours = 45,
        int? weeklyMaxHours = null) =>
        JsonAsync(HttpMethod.Put, "/api/planning-rules", new
        {
            periodStart,
            periodEnd = periodStart.AddDays(weeks * 7),
            weeklyTargetHours,
            weeklyMaxHours
        });

    private Task<JsonElement> CreateDraftAsync(DateOnly week) =>
        JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", expected: HttpStatusCode.Created);

    private Task<JsonElement> PublishAsync(DateOnly week, bool acknowledgeGaps = false) =>
        JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish", new { acknowledgeGaps });

    private Task<JsonElement> CreateShiftAsync(DateOnly week, int required, DateTime start, DateTime end, string duty = "A") =>
        JsonAsync(
            HttpMethod.Post,
            $"/api/weeks/{week:yyyy-MM-dd}/shifts",
            new
            {
                start,
                end,
                shiftType = start.Hour >= 20 ? "Night" : "Day",
                requirements = new[] { new { duty, required } }
            },
            HttpStatusCode.Created);

    private async Task<JsonElement> AssignAsync(JsonElement shift, string employeeCode, string duty = "A") =>
        await JsonAsync(
            HttpMethod.Post,
            $"/api/shifts/{shift.GetProperty("id").GetInt32()}/assignments",
            new { employeeId = await UserIdAsync(employeeCode), duty },
            HttpStatusCode.Created);

    private async Task<int> FindPublishedShiftIdAsync(DateOnly week, Guid shiftKey)
    {
        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published");
        var shift = published.GetProperty("shifts")
            .EnumerateArray()
            .Single(item => item.GetProperty("shiftKey").GetGuid() == shiftKey);
        return shift.GetProperty("id").GetInt32();
    }

    private async Task PrepareEmployeeAsync(
        string code,
        bool qualified = true,
        string dutyCode = "A",
        string? fullName = null)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var employee = await context.Users.SingleOrDefaultAsync(user => user.Code == code);
        if (employee is null)
        {
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            employee = new User
            {
                Code = code,
                FullName = fullName ?? code,
                Role = UserRole.Employee,
                IsActive = true,
                PasswordHash = hasher.Hash(AuthWebApplicationFactory.EmployeePassword)
            };
            context.Users.Add(employee);
            await context.SaveChangesAsync();
        }

        var dutyId = await context.Duties
            .Where(duty => duty.Code == dutyCode)
            .Select(duty => duty.Id)
            .SingleAsync();
        var existingDuty = await context.UserDuties
            .SingleOrDefaultAsync(userDuty => userDuty.UserId == employee.Id && userDuty.DutyId == dutyId);
        if (qualified && existingDuty is null)
        {
            context.UserDuties.Add(new UserDuty { UserId = employee.Id, DutyId = dutyId });
        }
        else if (!qualified && existingDuty is not null)
        {
            context.UserDuties.Remove(existingDuty);
        }

        await context.SaveChangesAsync();
    }

    private async Task EnsureDutyAsync(string code, string name)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        if (!await context.Duties.AnyAsync(duty => duty.Code == code))
        {
            context.Duties.Add(new Duty { Code = code, Name = name });
            await context.SaveChangesAsync();
        }
    }

    private async Task<int> UserIdAsync(string code)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        return await context.Users
            .Where(user => user.Code == code)
            .Select(user => user.Id)
            .SingleAsync();
    }

    private async Task<string> LoginAsync(string code, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { code, password });
        var body = await ReadAsync(response, HttpStatusCode.OK);
        return body.GetProperty("token").GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? payload = null, string? token = null)
    {
        managerToken ??= await LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword);
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? managerToken);
        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        return await client.SendAsync(request);
    }

    private async Task<JsonElement> JsonAsync(
        HttpMethod method,
        string path,
        object? payload = null,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await SendAsync(method, path, payload);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Beklenen: {expected}; gelen: {response.StatusCode}; gövde: {body}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }

    private static async Task<JsonElement> ErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        using (response)
        {
            var error = await ReadAsync(response, status);
            Assert.Equal(code, error.GetProperty("code").GetString());
            return error;
        }
    }

    private static int FindEmployeeIndex(IReadOnlyList<JsonElement> items, string employeeCode)
    {
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index].GetProperty("employeeCode").GetString() == employeeCode)
            {
                return index;
            }
        }

        return -1;
    }

    // Her test 4 haftalık ayrı bir dönem kullanır; komşu hafta kontrolleri çakışmasın diye 2 hafta boşluk bırakılır.
    private static DateOnly PeriodStart(int periodIndex) => new DateOnly(2027, 1, 4).AddDays(periodIndex * 42);

    private static DateTime At(DateOnly week, int dayOffset, int hour) =>
        week.AddDays(dayOffset).ToDateTime(new TimeOnly(hour, 0));

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }
}
