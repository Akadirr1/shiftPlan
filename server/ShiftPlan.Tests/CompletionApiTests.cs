using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Models;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public sealed class CompletionApiTests : IClassFixture<AuthWebApplicationFactory>
{
    private readonly AuthWebApplicationFactory factory;
    private readonly HttpClient client;

    public CompletionApiTests(AuthWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Suggestions_168Of180Hours_PrefersDayAfterNightAndReaches180()
    {
        var firstWeek = new DateOnly(2027, 1, 4);
        var lastWeek = firstWeek.AddDays(21);
        var employee = await AddEmployeeAsync("T001");
        await SetPlanningRuleAsync(firstWeek, weeklyMaxHours: 48);
        await AddPlanAsync(firstWeek, 1, DayShifts(firstWeek, 4, employee));
        await AddPlanAsync(firstWeek.AddDays(7), 1, DayShifts(firstWeek.AddDays(7), 3, employee));
        await AddPlanAsync(firstWeek.AddDays(14), 1, DayShifts(firstWeek.AddDays(14), 4, employee));
        await AddPlanAsync(lastWeek, null,
            DayShift(lastWeek, 0),
            NightShift(lastWeek, 0, employee), NightShift(lastWeek, 1, employee), NightShift(lastWeek, 2, employee),
            NightShift(lastWeek, 3), DayShift(lastWeek, 4), DayShift(lastWeek, 6));

        var result = await SuggestionsAsync(employee, lastWeek);

        Assert.Equal(168, result.GetProperty("plannedHours").GetDouble());
        Assert.Equal(180, result.GetProperty("targetHours").GetDouble());
        Assert.Equal(12, result.GetProperty("missingHours").GetDouble());
        var suggestions = result.GetProperty("suggestions").EnumerateArray().ToList();
        Assert.Equal(
            [("2027-01-29T08:00:00", "After"), ("2027-01-28T20:00:00", "After"), ("2027-01-25T08:00:00", "Before")],
            suggestions.Select(suggestion => (suggestion.GetProperty("start").GetString()!, suggestion.GetProperty("position").GetString()!)));
        Assert.All(suggestions, suggestion => Assert.Equal(180, suggestion.GetProperty("expectedHours").GetDouble()));
        Assert.Equal("Önceki vardiya gece olduğu için gündüz önerildi.", suggestions[0].GetProperty("reason").GetString());

        await SetPlanningRuleAsync(firstWeek, weeklyMaxHours: 47);
        var limited = await SuggestionsAsync(employee, lastWeek);
        Assert.Equal(12, limited.GetProperty("missingHours").GetDouble());
        Assert.Empty(limited.GetProperty("suggestions").EnumerateArray());

        await SetPlanningRuleAsync(firstWeek, weeklyMaxHours: 48);
        await JsonAsync(HttpMethod.Post, $"/api/shifts/{suggestions[0].GetProperty("shiftId").GetInt32()}/assignments",
            new { employeeId = employee, duty = "A" }, HttpStatusCode.Created);
        var completed = await SuggestionsAsync(employee, lastWeek);
        Assert.Equal(180, completed.GetProperty("plannedHours").GetDouble());
        Assert.Equal(0, completed.GetProperty("missingHours").GetDouble());
        Assert.Empty(completed.GetProperty("suggestions").EnumerateArray());
    }

    [Fact]
    public async Task Suggestions_DayBlock_PrefersNightAndSkipsFullShift()
    {
        var week = new DateOnly(2027, 3, 1);
        var employee = await AddEmployeeAsync("T011");
        var other = await AddEmployeeAsync("T012");
        await SetPlanningRuleAsync(week, weeklyMaxHours: null);
        await AddPlanAsync(week, null, DayShift(week, 1, employee), DayShift(week, 2), NightShift(week, 2), DayShift(week, 0, other));

        var suggestions = (await SuggestionsAsync(employee, week)).GetProperty("suggestions").EnumerateArray().ToList();

        Assert.Equal(["Night", "Day"], suggestions.Select(suggestion => suggestion.GetProperty("shiftType").GetString()!));
        Assert.Equal("Önceki vardiya gündüz olduğu için gece önerildi.", suggestions[0].GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Suggestions_WithoutDraft_ReturnsHoursOnly_AndInvalidRequestsAreRejected()
    {
        var week = new DateOnly(2027, 4, 5);
        var employee = await AddEmployeeAsync("T021");
        await SetPlanningRuleAsync(week, weeklyMaxHours: null);
        await AddPlanAsync(week, 1, DayShift(week, 0, employee), DayShift(week, 1));

        var result = await SuggestionsAsync(employee, week);

        Assert.Equal(168, result.GetProperty("missingHours").GetDouble());
        Assert.Empty(result.GetProperty("suggestions").EnumerateArray());
        await JsonAsync(HttpMethod.Get, "/api/employees/999999/completion-suggestions?weekStart=2027-04-05", null, HttpStatusCode.NotFound);
        await JsonAsync(HttpMethod.Get, $"/api/employees/{employee}/completion-suggestions?weekStart=2027-04-06", null, HttpStatusCode.BadRequest);
        await JsonAsync(HttpMethod.Get, $"/api/employees/{employee}/completion-suggestions", null, HttpStatusCode.BadRequest);
        await JsonAsync(HttpMethod.Get, $"/api/employees/{employee}/completion-suggestions?weekStart=2027-04-05", null,
            HttpStatusCode.Forbidden, await LoginAsync("T021", AuthWebApplicationFactory.EmployeePassword));
    }

    [Fact]
    public async Task CycleDraft_CopiesPreviousWeekShifts_AndContinuesCycle()
    {
        var previousWeek = new DateOnly(2027, 6, 7);
        var week = previousWeek.AddDays(7);
        var firstCycle = previousWeek.AddDays(-1);
        var secondCycle = previousWeek.AddDays(1);
        var cycles = new Dictionary<int, DateOnly>
        {
            [await AddEmployeeAsync("D001", firstCycle)] = firstCycle,
            [await AddEmployeeAsync("D002", firstCycle)] = firstCycle,
            [await AddEmployeeAsync("D003", secondCycle)] = secondCycle,
            [await AddEmployeeAsync("D004", secondCycle)] = secondCycle
        };
        await AddEmployeeAsync("D000", firstCycle, isAvailable: false);
        await SetPlanningRuleAsync(previousWeek, weeklyMaxHours: 48);
        var template = Enumerable.Range(0, 7).SelectMany(day => new[] { DayShift(previousWeek, day), NightShift(previousWeek, day) }).ToArray();
        await AddPlanAsync(previousWeek, 1, template);

        await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", new { suggestFromCycle = true }, HttpStatusCode.Created);

        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        var shifts = draft.GetProperty("shifts").EnumerateArray().ToList();
        Assert.Equal(template.Select(shift => shift.Start.AddDays(7)).Order(), shifts.Select(shift => shift.GetProperty("start").GetDateTime()));
        Assert.Empty(template.Select(shift => shift.ShiftKey).Intersect(shifts.Select(shift => shift.GetProperty("shiftKey").GetGuid())));
        Assert.Equal(0, draft.GetProperty("totalOpen").GetInt32());
        var assigned = shifts.Select(shift => (Start: shift.GetProperty("start").GetDateTime(), End: shift.GetProperty("end").GetDateTime(),
            EmployeeId: Assert.Single(AssignedIds(shift)))).ToList();
        Assert.All(assigned, item => Assert.True(CycleCalendar.IsWorkDay(cycles[item.EmployeeId], DateOnly.FromDateTime(item.Start))));
        Assert.DoesNotContain(assigned, first => assigned.Any(second => second.EmployeeId == first.EmployeeId && second.Start == first.End));
    }

    [Fact]
    public async Task CycleDraft_FromPublishedWeek_KeepsAssignmentsAndFillsGaps()
    {
        var week = new DateOnly(2027, 8, 2);
        var existing = await AddEmployeeAsync("D011");
        var cycleEmployee = await AddEmployeeAsync("D012", week);
        await SetPlanningRuleAsync(week, weeklyMaxHours: null);
        await AddPlanAsync(week, 1, DayShift(week, 0, existing), DayShift(week, 1), DayShift(week, 2));

        var draft = await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", new { suggestFromCycle = true }, HttpStatusCode.Created);

        var assigned = draft.GetProperty("shifts").EnumerateArray().Select(shift => AssignedIds(shift).ToArray()).ToList();
        Assert.Equal([existing], assigned[0]);
        Assert.Equal([cycleEmployee], assigned[1]);
        Assert.Empty(assigned[2]);
    }

    [Fact]
    public async Task CycleDraft_NothingPublishedBefore_StaysEmpty()
    {
        var draft = await JsonAsync(HttpMethod.Post, "/api/weeks/2027-10-04/draft", new { suggestFromCycle = true }, HttpStatusCode.Created);

        Assert.Empty(draft.GetProperty("shifts").EnumerateArray());
    }

    private static IEnumerable<int> AssignedIds(JsonElement shift) =>
        shift.GetProperty("requirements").EnumerateArray()
            .SelectMany(requirement => requirement.GetProperty("assignments").EnumerateArray())
            .Select(assignment => assignment.GetProperty("employeeId").GetInt32());

    private Task<JsonElement> SuggestionsAsync(int employeeId, DateOnly week) =>
        JsonAsync(HttpMethod.Get, $"/api/employees/{employeeId}/completion-suggestions?weekStart={week:yyyy-MM-dd}");

    private async Task SetPlanningRuleAsync(DateOnly periodStart, int? weeklyMaxHours) =>
        await JsonAsync(HttpMethod.Put, "/api/planning-rules",
            new { periodStart, periodEnd = periodStart.AddDays(28), weeklyTargetHours = 45, weeklyMaxHours });

    private async Task<int> AddEmployeeAsync(string code, DateOnly? cycleStart = null, bool isAvailable = true)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var employee = new User
        {
            Code = code,
            FullName = code,
            Role = UserRole.Employee,
            CycleStart = cycleStart,
            PasswordHash = await context.Users.Where(user => user.Code == "G001").Select(user => user.PasswordHash).SingleAsync(),
            UserDuties = [new UserDuty { Duty = await context.Duties.SingleAsync(duty => duty.Code == "A") }]
        };
        if (isAvailable)
        {
            employee.Availabilities.Add(new Availability { Start = new DateTime(2027, 1, 1), End = new DateTime(2028, 1, 1) });
        }

        context.Users.Add(employee);
        await context.SaveChangesAsync();
        return employee.Id;
    }

    // Sürüm verilmezse plan taslak olarak eklenir.
    private async Task AddPlanAsync(DateOnly week, int? version, params Shift[] shifts)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var dutyId = await context.Duties.Where(duty => duty.Code == "A").Select(duty => duty.Id).SingleAsync();
        foreach (var requirement in shifts.SelectMany(shift => shift.Requirements))
        {
            requirement.DutyId = dutyId;
        }

        context.ScheduleVersions.Add(new ScheduleVersion
        {
            WeekStart = week,
            Version = version,
            Status = version is null ? ScheduleStatus.Draft : ScheduleStatus.Published,
            CreatedAt = DateTime.UtcNow,
            PublishedAt = version is null ? null : DateTime.UtcNow,
            Shifts = shifts
        });
        await context.SaveChangesAsync();
    }

    private async Task<string> LoginAsync(string code, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { code, password });
        return (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("token").GetString()!;
    }

    private async Task<JsonElement> JsonAsync(HttpMethod method, string path, object? body = null,
        HttpStatusCode expected = HttpStatusCode.OK, string? token = null)
    {
        using var request = new HttpRequestMessage(method, path);
        token ??= await LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Beklenen: {expected}; gelen: {response.StatusCode}; gövde: {body}");
        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }

    private static Shift[] DayShifts(DateOnly week, int count, int employeeId) =>
        Enumerable.Range(0, count).Select(day => DayShift(week, day, employeeId)).ToArray();

    private static Shift DayShift(DateOnly week, int day, params int[] employeeIds) => NewShift(week, day, 8, ShiftType.Day, employeeIds);
    private static Shift NightShift(DateOnly week, int day, params int[] employeeIds) => NewShift(week, day, 20, ShiftType.Night, employeeIds);

    private static Shift NewShift(DateOnly week, int day, int startHour, ShiftType shiftType, int[] employeeIds)
    {
        var start = week.AddDays(day).ToDateTime(new TimeOnly(startHour, 0));
        return new Shift
        {
            ShiftKey = Guid.NewGuid(),
            Start = start,
            End = start.AddHours(12),
            ShiftType = shiftType,
            Requirements =
            [
                new ShiftRequirement
                {
                    Required = 1,
                    Assignments = employeeIds.Select(employeeId => new Assignment { UserId = employeeId }).ToList()
                }
            ]
        };
    }
}
