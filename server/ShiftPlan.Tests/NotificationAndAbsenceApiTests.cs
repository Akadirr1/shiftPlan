using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public sealed class NotificationAndAbsenceApiTests : IClassFixture<AuthWebApplicationFactory>
{
    private readonly AuthWebApplicationFactory factory;
    private readonly HttpClient client;

    public NotificationAndAbsenceApiTests(AuthWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Publish_NotifiesEachEmployeeWithShiftOnce()
    {
        var week = Week(0);
        var assigned = await AddEmployeeAsync("N001");
        await AddEmployeeAsync("N002");
        await AddPlanAsync(week, null, DayShift(week, 0, 1, assigned), DayShift(week, 1, 1, assigned));

        await PublishAsync(week);

        var notification = Assert.Single(await NotificationsAsync("N001"));
        Assert.Equal("SchedulePublished", notification.GetProperty("kind").GetString());
        Assert.Equal("4 Ocak haftasının planı yayımlandı.", notification.GetProperty("message").GetString());
        Assert.False(notification.GetProperty("isRead").GetBoolean());
        Assert.EndsWith("Z", notification.GetProperty("createdAt").GetString());
        Assert.Empty(await NotificationsAsync("N002"));
    }

    [Fact]
    public async Task Republish_AlsoNotifiesEmployeeWhoseShiftWasRemoved()
    {
        var week = Week(1);
        var staying = await AddEmployeeAsync("N011");
        var removed = await AddEmployeeAsync("N012");
        await AddPlanAsync(week, null, DayShift(week, 0, 1, staying), DayShift(week, 1, 1, removed));
        await PublishAsync(week);
        var manager = await LoginManagerAsync();
        var draft = await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", manager, new { }, HttpStatusCode.Created);
        var removedShift = draft.GetProperty("shifts").EnumerateArray().Last();
        await JsonAsync(HttpMethod.Delete, $"/api/shifts/{removedShift.GetProperty("id").GetInt32()}", manager, null, HttpStatusCode.NoContent);

        await PublishAsync(week);

        Assert.Equal(2, (await NotificationsAsync("N011")).Count);
        Assert.Equal(2, (await NotificationsAsync("N012")).Count);
    }

    [Fact]
    public async Task Publish_NotificationSaveFails_PlanStaysPublished()
    {
        var week = Week(2);
        var employee = await AddEmployeeAsync("N021");
        await AddPlanAsync(week, null, DayShift(week, 0, 1, employee));
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailNotification BEFORE INSERT ON Notifications BEGIN SELECT RAISE(ABORT, 'yapay hata'); END");
        try
        {
            await PublishAsync(week);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TRIGGER FailNotification");
        }

        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published", await LoginManagerAsync());
        Assert.Equal(1, published.GetProperty("version").GetInt32());
        Assert.Empty(await NotificationsAsync("N021"));
    }

    [Fact]
    public async Task LeaveApproval_NotifiesOnlyRequesterAndNotUnchangedColleague()
    {
        var week = Week(3);
        var requester = await AddEmployeeAsync("N031");
        var colleague = await AddEmployeeAsync("N032");
        await AddPlanAsync(week, 1, DayShift(week, 0, 2, requester, colleague));
        var leave = await JsonAsync(HttpMethod.Post, "/api/requests/leave", await LoginAsync("N031"),
            new { start = At(week, 0, 0), end = At(week, 1, 0) }, HttpStatusCode.Created);

        await JsonAsync(HttpMethod.Post, $"/api/requests/{leave.GetProperty("id").GetInt32()}/approve",
            await LoginManagerAsync(), new { version = 1, reason = "Uygun." });

        var notifications = await NotificationsAsync("N031");
        Assert.Equal(["İzin talebin onaylandı.", "29 Mart haftasındaki vardiyaların değişti."],
            notifications.Select(notification => notification.GetProperty("message").GetString()!)
                .Order(StringComparer.Ordinal).Reverse());
        Assert.Empty(await NotificationsAsync("N032"));
    }

    [Fact]
    public async Task MarkAsRead_OnlyOwnerCanMark()
    {
        var owner = await AddEmployeeAsync("N041");
        await AddEmployeeAsync("N042");
        int olderId;
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<DataContext>();
            var older = new Notification { UserId = owner, Message = "Eski", CreatedAt = new DateTime(2026, 12, 20) };
            var newer = new Notification { UserId = owner, Message = "Yeni", CreatedAt = new DateTime(2026, 12, 21) };
            context.Notifications.AddRange(newer, older);
            await context.SaveChangesAsync();
            olderId = older.Id;
        }

        await ErrorAsync(HttpMethod.Post, $"/api/me/notifications/{olderId}/read", await LoginAsync("N042"), null, HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.All(await NotificationsAsync("N041"), notification => Assert.False(notification.GetProperty("isRead").GetBoolean()));

        await JsonAsync(HttpMethod.Post, $"/api/me/notifications/{olderId}/read", await LoginAsync("N041"), null, HttpStatusCode.NoContent);

        Assert.Collection(await NotificationsAsync("N041"),
            first => Assert.Equal(("Yeni", false), (first.GetProperty("message").GetString(), first.GetProperty("isRead").GetBoolean())),
            second => Assert.Equal(("Eski", true), (second.GetProperty("message").GetString(), second.GetProperty("isRead").GetBoolean())));
        using var withoutToken = await client.GetAsync("/api/me/notifications");
        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
    }

    [Fact]
    public async Task Absence_ReportAndVerify_OpensGapAndExcludesAbsentEmployee()
    {
        var week = Week(4);
        var absent = await AddEmployeeAsync("A001");
        var unskilled = await AddEmployeeAsync("A002", hasSkill: false);
        var shift = DayShift(week, 0, 1, absent);
        await AddPlanAsync(week, 1, shift);
        var token = await LoginAsync("A001");
        var manager = await LoginManagerAsync();
        var body = new { weekStart = week, shiftKey = shift.ShiftKey };

        var reported = await JsonAsync(HttpMethod.Post, "/api/absences", token, body, HttpStatusCode.Created);
        Assert.Equal("Reported", reported.GetProperty("status").GetString());
        await ErrorAsync(HttpMethod.Post, "/api/absences", token, body, HttpStatusCode.Conflict, "DUPLICATE_REQUEST");
        var id = reported.GetProperty("id").GetInt32();
        var listed = await FindAbsenceAsync(manager, "Reported", id);
        Assert.Equal(1, listed.GetProperty("openIfVerified").GetInt32());
        Assert.Equal("A", listed.GetProperty("duty").GetString());
        Assert.Equal([absent], await AssignedAsync(week));

        var verified = await JsonAsync(HttpMethod.Post, $"/api/absences/{id}/verify", manager, new { version = 1 });
        Assert.Equal("Verified", verified.GetProperty("status").GetString());
        Assert.Equal(2, Assert.Single(verified.GetProperty("newVersions").EnumerateArray()).GetProperty("version").GetInt32());
        Assert.Equal(1, Assert.Single(verified.GetProperty("openShifts").EnumerateArray()).GetProperty("open").GetInt32());
        Assert.Empty(await AssignedAsync(week));
        await ErrorAsync(HttpMethod.Post, $"/api/absences/{id}/verify", manager, new { version = 2 }, HttpStatusCode.Conflict, "ALREADY_DECIDED");
        await ErrorAsync(HttpMethod.Post, "/api/absences", token, body, HttpStatusCode.Conflict, "DUPLICATE_REQUEST");
        var listedAfter = await FindAbsenceAsync(manager, "Verified", id);
        Assert.Equal(1, listedAfter.GetProperty("openIfVerified").GetInt32());
        Assert.Equal(["AbsenceVerified", "SchedulePublished"],
            (await NotificationsAsync("A001")).Select(notification => notification.GetProperty("kind").GetString()!).Order());

        await AssertBackupRejectedAsync(week, shift.ShiftKey, absent, "ABSENT");
        await AssertBackupRejectedAsync(week, shift.ShiftKey, unskilled, "MISSING_SKILL");
        var backup = await AddEmployeeAsync("A003");
        var filled = await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/backup", manager,
            new { shiftKey = shift.ShiftKey, duty = "A", employeeId = backup });
        Assert.Equal(0, filled.GetProperty("remainingOpen").GetInt32());
    }

    [Fact]
    public async Task Absence_InvalidReports_AreRejected()
    {
        var week = Week(5);
        var owner = await AddEmployeeAsync("A011");
        await AddEmployeeAsync("A012");
        var shift = DayShift(week, 0, 1, owner);
        await AddPlanAsync(week, 1, shift);
        var otherToken = await LoginAsync("A012");
        var ownerToken = await LoginAsync("A011");
        var shiftKey = shift.ShiftKey;

        await ErrorAsync(HttpMethod.Post, "/api/absences", otherToken, new { weekStart = week, shiftKey }, HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(HttpMethod.Post, "/api/absences", await LoginManagerAsync(), new { weekStart = week, shiftKey }, HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(HttpMethod.Post, "/api/absences", ownerToken, new { weekStart = week.AddDays(1), shiftKey }, HttpStatusCode.BadRequest, "VALIDATION");
        await ErrorAsync(HttpMethod.Post, "/api/absences", ownerToken, new { weekStart = week }, HttpStatusCode.BadRequest, "VALIDATION");
        await ErrorAsync(HttpMethod.Post, "/api/absences", ownerToken, new { weekStart = week, shiftKey = Guid.NewGuid() }, HttpStatusCode.NotFound, "NOT_FOUND");
        await ErrorAsync(HttpMethod.Get, "/api/absences", ownerToken, null, HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(HttpMethod.Post, "/api/absences/999999/verify", ownerToken, new { version = 1 }, HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(HttpMethod.Post, "/api/absences/999999/verify", await LoginManagerAsync(), new { version = 1 }, HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Verify_EmployeeAlreadyLeftShift_DoesNotCreateNewVersion()
    {
        var week = Week(6);
        var employee = await AddEmployeeAsync("A021");
        var shift = DayShift(week, 0, 1, employee);
        await AddPlanAsync(week, 1, shift);
        var token = await LoginAsync("A021");
        var manager = await LoginManagerAsync();
        var absence = await JsonAsync(HttpMethod.Post, "/api/absences", token, new { weekStart = week, shiftKey = shift.ShiftKey }, HttpStatusCode.Created);
        var leave = await JsonAsync(HttpMethod.Post, "/api/requests/leave", token, new { start = At(week, 0, 0), end = At(week, 1, 0) }, HttpStatusCode.Created);
        await JsonAsync(HttpMethod.Post, $"/api/requests/{leave.GetProperty("id").GetInt32()}/approve", manager, new { version = 1, reason = "Uygun." });
        var id = absence.GetProperty("id").GetInt32();

        await ErrorAsync(HttpMethod.Post, $"/api/absences/{id}/verify", manager, new { version = 5 }, HttpStatusCode.Conflict, "STALE_VERSION");
        var verified = await JsonAsync(HttpMethod.Post, $"/api/absences/{id}/verify", manager, new { version = 1 });

        Assert.Empty(verified.GetProperty("newVersions").EnumerateArray());
        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published", manager);
        Assert.Equal(2, published.GetProperty("version").GetInt32());
    }

    private async Task AssertBackupRejectedAsync(DateOnly week, Guid shiftKey, int employeeId, string reason)
    {
        var error = await ErrorAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/backup", await LoginManagerAsync(),
            new { shiftKey, duty = "A", employeeId }, HttpStatusCode.Conflict, "RULE_VIOLATION");
        Assert.Equal(reason, Assert.Single(error.GetProperty("reasons").EnumerateArray()).GetProperty("code").GetString());
    }

    private async Task<JsonElement> FindAbsenceAsync(string manager, string status, int id)
    {
        var absences = await JsonAsync(HttpMethod.Get, $"/api/absences?status={status}", manager);
        return absences.EnumerateArray().Single(absence => absence.GetProperty("id").GetInt32() == id);
    }

    private async Task PublishAsync(DateOnly week) =>
        await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish", await LoginManagerAsync(), new { acknowledgeGaps = true });

    private async Task<List<JsonElement>> NotificationsAsync(string code) =>
        (await JsonAsync(HttpMethod.Get, "/api/me/notifications", await LoginAsync(code))).EnumerateArray().ToList();

    private async Task<int> AddEmployeeAsync(string code, bool hasSkill = true)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var passwordHash = await context.Users.Where(user => user.Code == "G001").Select(user => user.PasswordHash).SingleAsync();
        var employee = new User { Code = code, FullName = code, Role = UserRole.Employee, PasswordHash = passwordHash };
        employee.Availabilities.Add(new Availability { Start = new DateTime(2027, 1, 1), End = new DateTime(2029, 1, 1) });
        if (hasSkill)
        {
            employee.UserDuties.Add(new UserDuty { Duty = await context.Duties.SingleAsync(duty => duty.Code == "A") });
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

        var plan = new ScheduleVersion { WeekStart = week, Status = ScheduleStatus.Draft, CreatedAt = DateTime.UtcNow, Shifts = shifts };
        if (version is not null)
        {
            plan.Version = version;
            plan.Status = ScheduleStatus.Published;
            plan.PublishedAt = DateTime.UtcNow;
            plan.PublishedBy = await context.Users.SingleAsync(user => user.Code == "Y001");
        }

        context.ScheduleVersions.Add(plan);
        await context.SaveChangesAsync();
    }

    private async Task<int[]> AssignedAsync(DateOnly week)
    {
        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published", await LoginManagerAsync());
        return published.GetProperty("shifts").EnumerateArray()
            .SelectMany(shift => shift.GetProperty("requirements").EnumerateArray())
            .SelectMany(requirement => requirement.GetProperty("assignments").EnumerateArray())
            .Select(assignment => assignment.GetProperty("employeeId").GetInt32())
            .ToArray();
    }

    private Task<string> LoginManagerAsync() => LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

    private async Task<string> LoginAsync(string code, string password = AuthWebApplicationFactory.EmployeePassword)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { code, password });
        return (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("token").GetString()!;
    }

    private async Task<JsonElement> JsonAsync(
        HttpMethod method, string path, string token, object? body = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await client.SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private async Task<JsonElement> ErrorAsync(
        HttpMethod method, string path, string token, object? body, HttpStatusCode expected, string code)
    {
        var error = await JsonAsync(method, path, token, body, expected);
        Assert.Equal(code, error.GetProperty("code").GetString());
        return error;
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Beklenen: {expected}; gelen: {response.StatusCode}; gövde: {body}");
        if (expected == HttpStatusCode.NoContent)
        {
            return default;
        }

        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }

    private static DateOnly Week(int index) => new DateOnly(2027, 1, 4).AddDays(index * 28);

    private static DateTime At(DateOnly week, int day, int hour) => week.AddDays(day).ToDateTime(new TimeOnly(hour, 0));

    private static Shift DayShift(DateOnly week, int day, int required, params int[] employeeIds) => new()
    {
        ShiftKey = Guid.NewGuid(),
        Start = At(week, day, 8),
        End = At(week, day, 20),
        ShiftType = ShiftType.Day,
        Requirements =
        [
            new ShiftRequirement
            {
                Required = required,
                Assignments = employeeIds.Select(employeeId => new Assignment { UserId = employeeId }).ToList()
            }
        ]
    };
}
