using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public sealed class RequestApiTests : IClassFixture<AuthWebApplicationFactory>
{
    private readonly AuthWebApplicationFactory factory;
    private readonly HttpClient client;

    public RequestApiTests(AuthWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Leave_PreviewApproveAndBackup_OpensThenClosesGap()
    {
        var week = Week(0);
        var first = await AddEmployeeAsync("L001");
        var second = await AddEmployeeAsync("L002");
        var backup = await AddEmployeeAsync("L003");
        var shift = DayShift(week, 3, 2, first, second);
        await PublishPlanAsync(week, shift);
        var token = await LoginAsync("L001");
        var manager = await LoginManagerAsync();

        var leave = await JsonAsync(HttpMethod.Post, "/api/requests/leave", token, LeaveBody(week, 3, 4), HttpStatusCode.Created);
        Assert.Equal("Pending", leave.GetProperty("status").GetString());
        Assert.EndsWith("Z", leave.GetProperty("createdAt").GetString());
        await ErrorAsync(HttpMethod.Post, "/api/requests/leave", token, LeaveBody(week, 3, 5), HttpStatusCode.Conflict, "DUPLICATE_REQUEST");
        Assert.Equal([first, second], await AssignedAsync(week, shift.ShiftKey));

        var id = leave.GetProperty("id").GetInt32();
        var preview = await JsonAsync(HttpMethod.Get, $"/api/requests/{id}/preview", manager);
        Assert.True(preview.GetProperty("canApprove").GetBoolean());
        var affected = Assert.Single(preview.GetProperty("affectedShifts").EnumerateArray());
        Assert.Equal(2, affected.GetProperty("required").GetInt32());
        Assert.Equal(2, affected.GetProperty("assignedBefore").GetInt32());
        Assert.Equal(1, affected.GetProperty("assignedAfter").GetInt32());
        var hours = Assert.Single(preview.GetProperty("hours").EnumerateArray());
        Assert.Equal(12, hours.GetProperty("before").GetDouble());
        Assert.Equal(0, hours.GetProperty("after").GetDouble());
        Assert.Equal(1, await LatestVersionAsync(week));

        var approved = await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("Yedek ayarlandı."));
        Assert.Equal("Approved", approved.GetProperty("status").GetString());
        Assert.Equal(2, Assert.Single(approved.GetProperty("newVersions").EnumerateArray()).GetProperty("version").GetInt32());
        Assert.Equal(1, Assert.Single(approved.GetProperty("openShifts").EnumerateArray()).GetProperty("open").GetInt32());
        Assert.Equal([second], await AssignedAsync(week, shift.ShiftKey));

        var mine = Assert.Single((await JsonAsync(HttpMethod.Get, "/api/me/requests", token)).EnumerateArray());
        Assert.Equal("Approved", mine.GetProperty("status").GetString());
        Assert.Equal("Yedek ayarlandı.", mine.GetProperty("decision").GetProperty("reason").GetString());
        await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("Tekrar", 2), HttpStatusCode.Conflict, "ALREADY_DECIDED");
        await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/reject", manager, Decision("Tekrar", 2), HttpStatusCode.Conflict, "ALREADY_DECIDED");
        await ErrorAsync(HttpMethod.Get, $"/api/requests/{id}/preview", manager, null, HttpStatusCode.Conflict, "ALREADY_DECIDED");
        Assert.Equal(2, await LatestVersionAsync(week));

        var filled = await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/backup", manager,
            new { shiftKey = shift.ShiftKey, duty = "A", employeeId = backup });
        Assert.Equal(0, filled.GetProperty("remainingOpen").GetInt32());
    }

    [Fact]
    public async Task Leave_TouchingSundayNightShift_ChangesPreviousWeekPlanOnly()
    {
        var week = Week(1);
        var employee = await AddEmployeeAsync("L011");
        var sundayNight = NewShift(At(week, 6, 20), At(week, 7, 8), 1, employee);
        var tuesday = DayShift(week.AddDays(7), 1, 1, employee);
        await PublishPlanAsync(week, sundayNight);
        await PublishPlanAsync(week.AddDays(7), tuesday);
        var token = await LoginAsync("L011");
        var manager = await LoginManagerAsync();

        var id = await CreateAsync("leave", token, LeaveBody(week, 7, 8));
        var preview = await JsonAsync(HttpMethod.Get, $"/api/requests/{id}/preview", manager);
        var hours = Assert.Single(preview.GetProperty("hours").EnumerateArray());
        Assert.Equal(24, hours.GetProperty("before").GetDouble());
        Assert.Equal(12, hours.GetProperty("after").GetDouble());
        await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("Uygun."));

        Assert.Empty(await AssignedAsync(week, sundayNight.ShiftKey));
        Assert.Equal(1, await LatestVersionAsync(week.AddDays(7)));
        Assert.Equal([employee], await AssignedAsync(week.AddDays(7), tuesday.ShiftKey));
    }

    [Fact]
    public async Task Leave_WithoutAffectedShift_IsApprovedWithoutNewVersion()
    {
        await AddEmployeeAsync("L021");
        var id = await CreateAsync("leave", await LoginAsync("L021"), LeaveBody(Week(2), 0, 1));

        var approved = await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", await LoginManagerAsync(), Decision("Uygun."));

        Assert.Empty(approved.GetProperty("newVersions").EnumerateArray());
        Assert.Empty(approved.GetProperty("openShifts").EnumerateArray());
    }

    [Fact]
    public async Task Reject_RequiresReasonAndCurrentVersion_AndKeepsPlan()
    {
        var week = Week(3);
        var employee = await AddEmployeeAsync("L031");
        var shift = DayShift(week, 0, 1, employee);
        await PublishPlanAsync(week, shift);
        var token = await LoginAsync("L031");
        var manager = await LoginManagerAsync();
        var id = await CreateAsync("leave", token, LeaveBody(week, 0, 1));

        foreach (var action in new[] { "approve", "reject" })
        {
            await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/{action}", manager, Decision("   "), HttpStatusCode.BadRequest, "VALIDATION");
            await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/{action}", manager, Decision("Olur", 7), HttpStatusCode.Conflict, "STALE_VERSION");
            await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/{action}", token, Decision("Olur"), HttpStatusCode.Forbidden, "FORBIDDEN");
        }

        await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/reject", manager, Decision("O gün yedek bulunamadı."));

        Assert.Equal(1, await LatestVersionAsync(week));
        Assert.Equal([employee], await AssignedAsync(week, shift.ShiftKey));
        var rejected = (await JsonAsync(HttpMethod.Get, "/api/requests?status=Rejected", manager)).EnumerateArray()
            .Single(request => request.GetProperty("id").GetInt32() == id);
        Assert.Equal("L031", rejected.GetProperty("employeeCode").GetString());
        Assert.Equal("Y001", rejected.GetProperty("decision").GetProperty("decidedBy").GetString());
        var pending = await JsonAsync(HttpMethod.Get, "/api/requests?status=Pending", manager);
        Assert.DoesNotContain(pending.EnumerateArray(), request => request.GetProperty("id").GetInt32() == id);
        await ErrorAsync(HttpMethod.Get, "/api/requests/999999/preview", manager, null, HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Theory]
    [InlineData("2027-06-02T00:00:00", "2027-06-01T00:00:00")]
    [InlineData("2027-06-01T00:00:00", "2027-06-01T00:00:00")]
    [InlineData(null, "2027-06-01T00:00:00")]
    [InlineData("2027-06-01T00:00:00Z", "2027-06-02T00:00:00")]
    public async Task Leave_InvalidRange_Returns400(string? start, string? end)
    {
        var token = await LoginAsync("G002");
        await ErrorAsync(HttpMethod.Post, "/api/requests/leave", token, new { start, end }, HttpStatusCode.BadRequest, "VALIDATION");
        Assert.Empty((await JsonAsync(HttpMethod.Get, "/api/me/requests", token)).EnumerateArray());
    }

    [Fact]
    public async Task Swap_Approve_ExchangesBothAssignments()
    {
        var swap = await PrepareSwapAsync(Week(4), "S001", "S002");
        var manager = await LoginManagerAsync();
        var options = (await JsonAsync(HttpMethod.Get, $"/api/weeks/{swap.Week:yyyy-MM-dd}/swap-options", swap.RequesterToken)).EnumerateArray();
        Assert.Equal(swap.OtherShift.ShiftKey, Assert.Single(options).GetProperty("shiftKey").GetGuid());
        var id = await CreateAsync("swap", swap.RequesterToken, swap.Body);

        var preview = await JsonAsync(HttpMethod.Get, $"/api/requests/{id}/preview", manager);
        Assert.True(preview.GetProperty("canApprove").GetBoolean());
        Assert.All(preview.GetProperty("affectedShifts").EnumerateArray(), shift =>
            Assert.Equal(shift.GetProperty("assignedBefore").GetInt32(), shift.GetProperty("assignedAfter").GetInt32()));
        Assert.Equal(2, preview.GetProperty("hours").GetArrayLength());
        await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("Uygun."));

        Assert.Equal(2, await LatestVersionAsync(swap.Week));
        Assert.Equal([swap.OtherId], await AssignedAsync(swap.Week, swap.MyShift.ShiftKey));
        Assert.Equal([swap.RequesterId], await AssignedAsync(swap.Week, swap.OtherShift.ShiftKey));
        var mine = Assert.Single((await JsonAsync(HttpMethod.Get, "/api/me/requests", swap.RequesterToken)).EnumerateArray());
        var details = mine.GetProperty("swap");
        Assert.Equal(swap.MyShift.ShiftKey, details.GetProperty("myShift").GetProperty("shiftKey").GetGuid());
        Assert.Equal(swap.OtherShift.ShiftKey, details.GetProperty("otherShift").GetProperty("shiftKey").GetGuid());
        Assert.Equal("S002", details.GetProperty("otherEmployeeCode").GetString());
    }

    [Fact]
    public async Task Swap_DatabaseFailsWhileSaving_KeepsBothOldAssignmentsAndPendingRequest()
    {
        var swap = await PrepareSwapAsync(Week(5), "S011", "S012");
        var manager = await LoginManagerAsync();
        var id = await CreateAsync("swap", swap.RequesterToken, swap.Body);
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER FailAssignment BEFORE INSERT ON Assignments BEGIN SELECT RAISE(ABORT, 'yapay hata'); END");
        try
        {
            await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("Uygun."), HttpStatusCode.Conflict, "STALE_VERSION");
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TRIGGER FailAssignment");
        }

        Assert.Equal(1, await LatestVersionAsync(swap.Week));
        Assert.Equal([swap.RequesterId], await AssignedAsync(swap.Week, swap.MyShift.ShiftKey));
        Assert.Equal([swap.OtherId], await AssignedAsync(swap.Week, swap.OtherShift.ShiftKey));
        await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("Uygun."));
        Assert.Equal([swap.OtherId], await AssignedAsync(swap.Week, swap.MyShift.ShiftKey));
    }

    [Theory]
    [InlineData(0, "S021", "S022", "ON_LEAVE")]
    [InlineData(2, "S023", "S024", "NOT_ASSIGNED")]
    public async Task Swap_OtherEmployeeGetsLeaveWhileWaiting_CannotBeApproved(
        int leaveDay, string requesterCode, string otherCode, string expectedReason)
    {
        var swap = await PrepareSwapAsync(Week(6 + leaveDay), requesterCode, otherCode);
        var manager = await LoginManagerAsync();
        var swapId = await CreateAsync("swap", swap.RequesterToken, swap.Body);
        var leaveId = await CreateAsync("leave", await LoginAsync(otherCode), LeaveBody(swap.Week, leaveDay, leaveDay + 1));
        await JsonAsync(HttpMethod.Post, $"/api/requests/{leaveId}/approve", manager, Decision("Uygun."));
        var versionBefore = await LatestVersionAsync(swap.Week);

        var preview = await JsonAsync(HttpMethod.Get, $"/api/requests/{swapId}/preview", manager);
        Assert.False(preview.GetProperty("canApprove").GetBoolean());
        var issue = Assert.Single(preview.GetProperty("issues").EnumerateArray());
        Assert.Equal(otherCode, issue.GetProperty("employeeCode").GetString());
        Assert.Equal(expectedReason, issue.GetProperty("code").GetString());
        var error = await ErrorAsync(HttpMethod.Post, $"/api/requests/{swapId}/approve", manager, Decision("Uygun."), HttpStatusCode.Conflict, "RULE_VIOLATION");
        Assert.Equal(expectedReason, Assert.Single(error.GetProperty("reasons").EnumerateArray()).GetProperty("code").GetString());

        Assert.Equal(versionBefore, await LatestVersionAsync(swap.Week));
        Assert.Equal([swap.RequesterId], await AssignedAsync(swap.Week, swap.MyShift.ShiftKey));
        await JsonAsync(HttpMethod.Post, $"/api/requests/{swapId}/reject", manager, Decision("Çalışan izinli."));
    }

    [Fact]
    public async Task Swap_EmployeeWithoutSkill_IsReportedForThatEmployee()
    {
        var swap = await PrepareSwapAsync(Week(10), "S031", "S032", otherHasSkill: false);
        var id = await CreateAsync("swap", swap.RequesterToken, swap.Body);

        var preview = await JsonAsync(HttpMethod.Get, $"/api/requests/{id}/preview", await LoginManagerAsync());

        var issue = Assert.Single(preview.GetProperty("issues").EnumerateArray());
        Assert.Equal("S032", issue.GetProperty("employeeCode").GetString());
        Assert.Equal("MISSING_SKILL", issue.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Swap_InvalidOrDuplicateRequests_AreRejected()
    {
        var swap = await PrepareSwapAsync(Week(11), "S041", "S042");
        await AddEmployeeAsync("S043");
        const string path = "/api/requests/swap";
        var weekStart = swap.Week;
        var myShiftKey = swap.MyShift.ShiftKey;
        var otherShiftKey = swap.OtherShift.ShiftKey;

        await ErrorAsync(HttpMethod.Post, path, await LoginAsync("S043"), swap.Body, HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(HttpMethod.Post, path, swap.RequesterToken,
            new { weekStart, myShiftKey, otherEmployeeId = swap.OtherId, otherShiftKey = myShiftKey }, HttpStatusCode.BadRequest, "VALIDATION");
        await ErrorAsync(HttpMethod.Post, path, swap.RequesterToken,
            new { weekStart, myShiftKey, otherEmployeeId = swap.RequesterId, otherShiftKey }, HttpStatusCode.BadRequest, "VALIDATION");
        await ErrorAsync(HttpMethod.Post, path, swap.RequesterToken,
            new { weekStart = weekStart.AddDays(1), myShiftKey, otherEmployeeId = swap.OtherId, otherShiftKey }, HttpStatusCode.BadRequest, "VALIDATION");
        await ErrorAsync(HttpMethod.Post, path, swap.RequesterToken,
            new { weekStart = weekStart.AddDays(700), myShiftKey, otherEmployeeId = swap.OtherId, otherShiftKey }, HttpStatusCode.NotFound, "NOT_FOUND");

        await CreateAsync("swap", swap.RequesterToken, swap.Body);
        await ErrorAsync(HttpMethod.Post, path, swap.RequesterToken, swap.Body, HttpStatusCode.Conflict, "DUPLICATE_REQUEST");
        await ErrorAsync(HttpMethod.Post, path, await LoginAsync("S042"),
            new { weekStart, myShiftKey = otherShiftKey, otherEmployeeId = swap.RequesterId, otherShiftKey = myShiftKey },
            HttpStatusCode.Conflict, "DUPLICATE_REQUEST");
    }

    [Theory]
    [InlineData("approve", 12, "C001")]
    [InlineData("reject", 13, "C002")]
    public async Task Decision_AnotherManagerDecidesFirst_OnlyFirstIsSaved(string secondAction, int weekIndex, string code)
    {
        var week = Week(weekIndex);
        var employee = await AddEmployeeAsync(code);
        await PublishPlanAsync(week, DayShift(week, 0, 1, employee));
        var manager = await LoginManagerAsync();
        var id = await CreateAsync("leave", await LoginAsync(code), LeaveBody(week, 0, 1));
        var interceptor = new BeforeSaveInterceptor(() =>
            JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", manager, Decision("İlk karar")));
        await using var slowFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddDbContext<DataContext>(options => options.AddInterceptors(interceptor))));
        using var slowClient = slowFactory.CreateClient();

        await ErrorAsync(HttpMethod.Post, $"/api/requests/{id}/{secondAction}", manager, Decision("İkinci karar"),
            HttpStatusCode.Conflict, "ALREADY_DECIDED", slowClient);

        Assert.Equal(2, await LatestVersionAsync(week));
        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<DataContext>().Requests.SingleAsync(request => request.Id == id);
        Assert.Equal(RequestStatus.Approved, saved.Status);
        Assert.Equal("İlk karar", saved.DecisionReason);
    }

    [Fact]
    public async Task Approve_AnnouncesAfterSaving_AndObserverErrorKeepsDecision()
    {
        var week = Week(14);
        var employee = await AddEmployeeAsync("E001");
        await PublishPlanAsync(week, DayShift(week, 0, 1, employee));
        var id = await CreateAsync("leave", await LoginAsync("E001"), LeaveBody(week, 0, 1));
        var observer = new FailingObserver();
        await using var observedFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IScheduleObserver>(observer)));
        using var observedClient = observedFactory.CreateClient();

        await JsonAsync(HttpMethod.Post, $"/api/requests/{id}/approve", await LoginManagerAsync(), Decision("Uygun."), httpClient: observedClient);

        Assert.Collection(observer.Events,
            first => Assert.Equal((id, employee, RequestStatus.Approved),
                (Assert.IsType<RequestDecided>(first).RequestId, ((RequestDecided)first).UserId, ((RequestDecided)first).Status)),
            second => Assert.Equal((week, 2),
                (Assert.IsType<SchedulePublished>(second).WeekStart, ((SchedulePublished)second).Version)));
        Assert.Equal(2, await LatestVersionAsync(week));
    }

    private sealed record PreparedSwap(DateOnly Week, int RequesterId, int OtherId, Shift MyShift, Shift OtherShift, string RequesterToken)
    {
        public object Body => new
        {
            weekStart = Week,
            myShiftKey = MyShift.ShiftKey,
            otherEmployeeId = OtherId,
            otherShiftKey = OtherShift.ShiftKey
        };
    }

    private async Task<PreparedSwap> PrepareSwapAsync(DateOnly week, string requesterCode, string otherCode, bool otherHasSkill = true)
    {
        var requesterId = await AddEmployeeAsync(requesterCode);
        var otherId = await AddEmployeeAsync(otherCode, otherHasSkill);
        var myShift = DayShift(week, 0, 1, requesterId);
        var otherShift = DayShift(week, 2, 1, otherId);
        await PublishPlanAsync(week, myShift, otherShift);
        return new PreparedSwap(week, requesterId, otherId, myShift, otherShift, await LoginAsync(requesterCode));
    }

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

    private async Task PublishPlanAsync(DateOnly week, params Shift[] shifts)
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
            Version = 1,
            Status = ScheduleStatus.Published,
            CreatedAt = DateTime.UtcNow,
            PublishedAt = DateTime.UtcNow,
            PublishedBy = await context.Users.SingleAsync(user => user.Code == "Y001"),
            Shifts = shifts
        });
        await context.SaveChangesAsync();
    }

    private async Task<int> LatestVersionAsync(DateOnly week)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        return (await context.ScheduleVersions.Where(version => version.WeekStart == week).MaxAsync(version => version.Version))!.Value;
    }

    private async Task<int[]> AssignedAsync(DateOnly week, Guid shiftKey)
    {
        var latestVersion = await LatestVersionAsync(week);
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        return await context.Assignments
            .Where(assignment => assignment.ShiftRequirement.Shift.ShiftKey == shiftKey
                && assignment.ShiftRequirement.Shift.ScheduleVersion.Version == latestVersion)
            .OrderBy(assignment => assignment.UserId)
            .Select(assignment => assignment.UserId)
            .ToArrayAsync();
    }

    private async Task<int> CreateAsync(string kind, string token, object body)
    {
        var created = await JsonAsync(HttpMethod.Post, $"/api/requests/{kind}", token, body, HttpStatusCode.Created);
        return created.GetProperty("id").GetInt32();
    }

    private Task<string> LoginManagerAsync() => LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword);

    private async Task<string> LoginAsync(string code, string password = AuthWebApplicationFactory.EmployeePassword)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { code, password });
        return (await ReadAsync(response, HttpStatusCode.OK)).GetProperty("token").GetString()!;
    }

    private async Task<JsonElement> JsonAsync(HttpMethod method, string path, string token, object? body = null,
        HttpStatusCode expected = HttpStatusCode.OK, HttpClient? httpClient = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await (httpClient ?? client).SendAsync(request);
        return await ReadAsync(response, expected);
    }

    private async Task<JsonElement> ErrorAsync(HttpMethod method, string path, string token, object? body,
        HttpStatusCode expected, string code, HttpClient? httpClient = null)
    {
        var error = await JsonAsync(method, path, token, body, expected, httpClient);
        Assert.Equal(code, error.GetProperty("code").GetString());
        return error;
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Beklenen: {expected}; gelen: {response.StatusCode}; gövde: {body}");
        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }

    private static object Decision(string reason, int version = 1) => new { version, reason };
    private static object LeaveBody(DateOnly week, int startDay, int endDay) => new { start = At(week, startDay, 0), end = At(week, endDay, 0) };
    private static DateOnly Week(int index) => new DateOnly(2027, 1, 4).AddDays(index * 28);
    private static DateTime At(DateOnly week, int day, int hour) => week.AddDays(day).ToDateTime(new TimeOnly(hour, 0));
    private static Shift DayShift(DateOnly week, int day, int required, params int[] employeeIds) =>
        NewShift(At(week, day, 8), At(week, day, 20), required, employeeIds);

    private static Shift NewShift(DateTime start, DateTime end, int required, params int[] employeeIds) => new()
    {
        ShiftKey = Guid.NewGuid(),
        Start = start,
        End = end,
        ShiftType = start.Hour >= 20 ? ShiftType.Night : ShiftType.Day,
        Requirements =
        [
            new ShiftRequirement
            {
                Required = required,
                Assignments = employeeIds.Select(employeeId => new Assignment { UserId = employeeId }).ToList()
            }
        ]
    };

    private sealed class BeforeSaveInterceptor(Func<Task> callback) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await callback();
            return result;
        }
    }

    private sealed class FailingObserver : IScheduleObserver
    {
        public List<ScheduleEvent> Events { get; } = [];

        public Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(scheduleEvent);
            throw new InvalidOperationException("Gözlemci hatası");
        }
    }
}
