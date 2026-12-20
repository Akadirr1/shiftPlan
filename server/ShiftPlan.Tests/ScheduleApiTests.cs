using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public sealed class ScheduleApiTests : IClassFixture<AuthWebApplicationFactory>, IDisposable
{
    private readonly AuthWebApplicationFactory defaultFactory;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private string? managerToken;

    public ScheduleApiTests(AuthWebApplicationFactory factory)
    {
        defaultFactory = factory;
        this.factory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmployeeAvailabilityReader>();
            services.AddScoped<IEmployeeAvailabilityReader, FakeEmployeeAvailabilityReader>();
        }));
        client = this.factory.CreateClient();
    }

    [Fact]
    public async Task Employee_SeesOnlyOwnPublishedShiftsAndNeverDrafts()
    {
        var week = Week(0);
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002");
        await CreateDraftAsync(week);
        var ownShift = await CreateShiftAsync(week);
        var otherShift = await CreateShiftAsync(week, start: At(week, 1, 8), end: At(week, 1, 20));
        await AssignAsync(ownShift, "G001");
        await AssignAsync(otherShift, "G002");
        var employeeToken = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);

        var unpublished = await JsonAsync(HttpMethod.Get, $"/api/me/schedule?weekStart={week:yyyy-MM-dd}", token: employeeToken);
        Assert.Equal(JsonValueKind.Null, unpublished.GetProperty("version").ValueKind);
        Assert.Equal(JsonValueKind.Null, unpublished.GetProperty("publishedAt").ValueKind);
        Assert.Empty(unpublished.GetProperty("shifts").EnumerateArray());
        Assert.Empty(unpublished.GetProperty("changes").EnumerateArray());
        await ErrorAsync(await SendAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft", token: employeeToken),
            HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", token: employeeToken),
            HttpStatusCode.Forbidden, "FORBIDDEN");
        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/shifts/{ownShift.GetProperty("id").GetInt32()}/assignments",
            new { employeeId = await UserIdAsync("G001"), duty = "A" }, employeeToken), HttpStatusCode.Forbidden, "FORBIDDEN");

        await PublishAsync(week);

        var published = await JsonAsync(HttpMethod.Get, $"/api/me/schedule?weekStart={week:yyyy-MM-dd}", token: employeeToken);
        Assert.Equal(1, published.GetProperty("version").GetInt32());
        Assert.EndsWith("Z", published.GetProperty("publishedAt").GetString());
        var ownPublished = Assert.Single(published.GetProperty("shifts").EnumerateArray());
        Assert.Equal(ownShift.GetProperty("shiftKey").GetGuid(), ownPublished.GetProperty("shiftKey").GetGuid());
        Assert.Equal("A", ownPublished.GetProperty("duty").GetString());
        Assert.Empty(published.GetProperty("changes").EnumerateArray());
        Assert.Equal(DateTimeKind.Unspecified, ownPublished.GetProperty("start").GetDateTime().Kind);
    }

    [Fact]
    public async Task Coverage_OneAssignmentInTwoPersonRequirement_RequiresGapAcknowledgement()
    {
        var week = Week(1);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week, required: 2);
        await AssignAsync(shift);

        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        Assert.Equal("Draft", draft.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, draft.GetProperty("version").ValueKind);
        Assert.Equal(JsonValueKind.Null, draft.GetProperty("publishedAt").ValueKind);
        Assert.Equal(1, draft.GetProperty("totalOpen").GetInt32());
        var requirement = Assert.Single(Assert.Single(draft.GetProperty("shifts").EnumerateArray()).GetProperty("requirements").EnumerateArray());
        Assert.Equal(1, requirement.GetProperty("assigned").GetInt32());
        Assert.Equal(1, requirement.GetProperty("open").GetInt32());

        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish", new { acknowledgeGaps = false }),
            HttpStatusCode.Conflict, "GAPS_NOT_ACKNOWLEDGED");
        var stillDraft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        Assert.Equal("Draft", stillDraft.GetProperty("status").GetString());
        await PublishAsync(week, acknowledgeGaps: true);
        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published");
        Assert.Equal(1, published.GetProperty("totalOpen").GetInt32());
    }

    [Fact]
    public async Task SecondPublication_IncreasesVersionCopiesStableKeysAndKeepsHistory()
    {
        var week = Week(2);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var firstShift = await CreateShiftAsync(week);
        var firstAssignment = await AssignAsync(firstShift);
        await PublishAsync(week);

        var draft = await CreateDraftAsync(week, new { suggestFromCycle = true });
        Assert.Equal(1, draft.GetProperty("basedOnVersion").GetInt32());
        Assert.False(draft.GetProperty("isStale").GetBoolean());
        var copiedShift = Assert.Single(draft.GetProperty("shifts").EnumerateArray());
        Assert.Equal(firstShift.GetProperty("shiftKey").GetGuid(), copiedShift.GetProperty("shiftKey").GetGuid());
        Assert.NotEqual(firstShift.GetProperty("id").GetInt32(), copiedShift.GetProperty("id").GetInt32());
        var copiedAssignment = Assert.Single(Assert.Single(copiedShift.GetProperty("requirements").EnumerateArray())
            .GetProperty("assignments").EnumerateArray());
        Assert.NotEqual(firstAssignment.GetProperty("id").GetInt32(), copiedAssignment.GetProperty("id").GetInt32());
        Assert.Equal(firstAssignment.GetProperty("employeeId").GetInt32(), copiedAssignment.GetProperty("employeeId").GetInt32());
        var secondPublication = await PublishAsync(week);
        Assert.Equal(2, secondPublication.GetProperty("version").GetInt32());

        var versions = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/versions");
        Assert.Equal(new[] { 2, 1 }, versions.EnumerateArray().Select(version => version.GetProperty("version").GetInt32()).ToArray());
        Assert.All(versions.EnumerateArray(), version =>
        {
            Assert.Equal("Y001", version.GetProperty("publishedBy").GetString());
            Assert.EndsWith("Z", version.GetProperty("publishedAt").GetString());
        });
        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published");
        Assert.Equal("Published", published.GetProperty("status").GetString());
        Assert.Equal(2, published.GetProperty("version").GetInt32());
        Assert.Equal(1, published.GetProperty("basedOnVersion").GetInt32());
        Assert.False(published.GetProperty("isStale").GetBoolean());
        Assert.EndsWith("Z", published.GetProperty("publishedAt").GetString());
        await ErrorAsync(await SendAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft"), HttpStatusCode.NotFound, "NOT_FOUND");
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        Assert.Equal(2, await context.ScheduleVersions.CountAsync(version => version.WeekStart == week));
        Assert.True(await context.Assignments.AnyAsync(assignment => assignment.Id == firstAssignment.GetProperty("id").GetInt32()));
    }

    [Fact]
    public async Task StaleDraft_IsRejectedAndReplacedFromLatestRevision()
    {
        var week = Week(3);
        await CreateDraftAsync(week);
        await CreateShiftAsync(week);
        await PublishAsync(week, acknowledgeGaps: true);
        var firstDraft = await CreateDraftAsync(week);
        await CreateRevisionAsync(week);

        var stale = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        Assert.True(stale.GetProperty("isStale").GetBoolean());
        Assert.Equal(1, stale.GetProperty("basedOnVersion").GetInt32());
        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish", new { acknowledgeGaps = true }),
            HttpStatusCode.Conflict, "STALE_DRAFT");
        var replacement = await CreateDraftAsync(week);
        Assert.False(replacement.GetProperty("isStale").GetBoolean());
        Assert.Equal(2, replacement.GetProperty("basedOnVersion").GetInt32());
        Assert.NotEqual(Assert.Single(firstDraft.GetProperty("shifts").EnumerateArray()).GetProperty("id").GetInt32(),
            Assert.Single(replacement.GetProperty("shifts").EnumerateArray()).GetProperty("id").GetInt32());

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        Assert.Equal(1, await context.ScheduleVersions.CountAsync(version => version.WeekStart == week && version.Status == ScheduleStatus.Draft));
    }

    [Fact]
    public async Task DraftLifecycle_EmptyBodyWorksMissingDraftIs404AndCurrentDraftIs409()
    {
        var week = Week(4);
        await ErrorAsync(await SendAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft"), HttpStatusCode.NotFound, "NOT_FOUND");
        await ErrorAsync(await SendAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published"), HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Empty((await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/versions")).EnumerateArray());
        var draft = await CreateDraftAsync(week);
        Assert.Equal(JsonValueKind.Null, draft.GetProperty("basedOnVersion").ValueKind);
        Assert.Equal(0, draft.GetProperty("totalOpen").GetInt32());
        Assert.Empty(draft.GetProperty("shifts").EnumerateArray());
        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", new { suggestFromCycle = false }),
            HttpStatusCode.Conflict, "DRAFT_EXISTS");
    }

    [Theory]
    [InlineData(0, "end")]
    [InlineData(1, "requirements")]
    [InlineData(2, "requirements[0].required")]
    [InlineData(3, "requirements")]
    [InlineData(4, "requirements")]
    [InlineData(5, "requirements")]
    [InlineData(6, "start")]
    [InlineData(7, "start")]
    [InlineData(8, "shiftType")]
    public async Task CreateShift_InvalidPayload_ReturnsValidationWithoutSaving(int scenario, string field)
    {
        var week = Week(5 + scenario);
        await CreateDraftAsync(week);
        var payload = new Dictionary<string, object?>
        {
            ["start"] = At(week, 0, 8),
            ["end"] = At(week, 0, 20),
            ["shiftType"] = "Day",
            ["requirements"] = new[] { new { duty = "A", required = 1.0 } }
        };
        switch (scenario)
        {
            case 0: payload["end"] = At(week, 0, 7); break;
            case 1: payload["requirements"] = new[] { new { duty = "A", required = 0 } }; break;
            case 2: payload["requirements"] = new[] { new { duty = "A", required = 1.5 } }; break;
            case 3: payload["requirements"] = new[] { new { duty = "UNKNOWN", required = 1 } }; break;
            case 4: payload["requirements"] = Array.Empty<object>(); break;
            case 5: payload["requirements"] = new[] { new { duty = "A", required = 1 }, new { duty = "A", required = 2 } }; break;
            case 6: payload["start"] = At(week, -1, 8); break;
            case 7: payload["start"] = At(week, 0, 8).ToString("yyyy-MM-ddTHH:mm:ss") + "Z"; break;
            case 8: payload["shiftType"] = "Unknown"; break;
        }

        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/shifts", payload), HttpStatusCode.BadRequest, "VALIDATION", field);
        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        Assert.Empty(draft.GetProperty("shifts").EnumerateArray());
    }

    [Fact]
    public async Task WeekStart_InvalidFormatNonMondayAndMissingQuery_ReturnValidation()
    {
        await ErrorAsync(await SendAsync(HttpMethod.Post, "/api/weeks/2026-12-22/draft"), HttpStatusCode.BadRequest, "VALIDATION", "weekStart");
        await ErrorAsync(await SendAsync(HttpMethod.Get, "/api/weeks/not-a-date/draft"), HttpStatusCode.BadRequest, "VALIDATION", "weekStart");
        var token = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);
        foreach (var query in new[] { "", "?weekStart=2026-12-22", "?weekStart=invalid" })
        {
            await ErrorAsync(await SendAsync(HttpMethod.Get, "/api/me/schedule" + query, token: token),
                HttpStatusCode.BadRequest, "VALIDATION", "weekStart");
        }
    }

    [Fact]
    public async Task Assignments_CheckSkillsCapacityAndPublishedRecordsCannotChange()
    {
        var week = Week(14);
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002", qualified: false);
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        var shiftId = shift.GetProperty("id").GetInt32();
        var missingSkill = await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/shifts/{shiftId}/assignments",
            new { employeeId = await UserIdAsync("G002"), duty = "A" }), HttpStatusCode.Conflict, "RULE_VIOLATION");
        Assert.Contains(missingSkill.GetProperty("reasons").EnumerateArray(), reason => reason.GetProperty("code").GetString() == "MISSING_SKILL");
        var assignment = await AssignAsync(shift);
        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/shifts/{shiftId}/assignments",
            new { employeeId = await UserIdAsync("G002"), duty = "A" }), HttpStatusCode.Conflict, "REQUIREMENT_FULL");
        await PublishAsync(week);

        await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/shifts/{shiftId}/assignments",
            new { employeeId = await UserIdAsync("G001"), duty = "A" }), HttpStatusCode.Conflict, "NOT_DRAFT");
        await ErrorAsync(await SendAsync(HttpMethod.Delete, $"/api/shifts/{shiftId}"), HttpStatusCode.Conflict, "NOT_DRAFT");
        await ErrorAsync(await SendAsync(HttpMethod.Put, $"/api/shifts/{shiftId}", ShiftBody(At(week, 0, 8), At(week, 0, 20))),
            HttpStatusCode.Conflict, "NOT_DRAFT");
        await ErrorAsync(await SendAsync(HttpMethod.Delete, $"/api/assignments/{assignment.GetProperty("id").GetInt32()}"),
            HttpStatusCode.Conflict, "NOT_DRAFT");
    }

    [Fact]
    public async Task AssignmentValidation_UsesSpecifiedCheckOrderAndRejectsInactiveEmployees()
    {
        var week = Week(15);
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        var path = $"/api/shifts/{shift.GetProperty("id").GetInt32()}/assignments";
        await ErrorAsync(await SendAsync(HttpMethod.Post, path, new { employeeId = -1, duty = "UNKNOWN" }),
            HttpStatusCode.BadRequest, "VALIDATION", "duty");
        foreach (var employeeId in new[] { -1, await UserIdAsync("Y001") })
        {
            await ErrorAsync(await SendAsync(HttpMethod.Post, path, new { employeeId, duty = "A" }), HttpStatusCode.NotFound, "NOT_FOUND");
        }

        var inactive = await ErrorAsync(await SendAsync(HttpMethod.Post, path,
            new { employeeId = await UserIdAsync("G009"), duty = "A" }), HttpStatusCode.BadRequest, "VALIDATION", "employeeId");
        Assert.Equal("Çalışan pasif.", inactive.GetProperty("fields").GetProperty("employeeId").GetString());
    }

    [Fact]
    public async Task Assignment_DefaultReaderRejectsEmployeeWithoutAvailabilityRecord()
    {
        var week = Week(28);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        using var defaultClient = defaultFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/shifts/{shift.GetProperty("id").GetInt32()}/assignments");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword));
        request.Content = JsonContent.Create(new { employeeId = await UserIdAsync("G001"), duty = "A" });

        var error = await ErrorAsync(await defaultClient.SendAsync(request), HttpStatusCode.Conflict, "RULE_VIOLATION");

        var reasons = error.GetProperty("reasons").EnumerateArray().ToArray();
        Assert.Contains(reasons, reason => reason.GetProperty("code").GetString() == "NO_AVAILABILITY_RECORD");
        Assert.Contains(reasons, reason => reason.GetProperty("code").GetString() == "MISSING_SKILL");
        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        var requirement = Assert.Single(Assert.Single(draft.GetProperty("shifts").EnumerateArray()).GetProperty("requirements").EnumerateArray());
        Assert.Empty(requirement.GetProperty("assignments").EnumerateArray());
        Assert.Equal(1, draft.GetProperty("totalOpen").GetInt32());
    }

    [Fact]
    public async Task EmployeeChanges_RemovingAssignmentCreatesRemovedAndPreservesFirstVersion()
    {
        var week = Week(16);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        await AssignAsync(shift);
        await PublishAsync(week);
        var draft = await CreateDraftAsync(week);
        var copiedShift = Assert.Single(draft.GetProperty("shifts").EnumerateArray());
        var assignment = Assert.Single(Assert.Single(copiedShift.GetProperty("requirements").EnumerateArray()).GetProperty("assignments").EnumerateArray());
        await JsonAsync(HttpMethod.Delete, $"/api/assignments/{assignment.GetProperty("id").GetInt32()}", expected: HttpStatusCode.NoContent);
        await PublishAsync(week, acknowledgeGaps: true);

        var token = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);
        var schedule = await JsonAsync(HttpMethod.Get, $"/api/me/schedule?weekStart={week:yyyy-MM-dd}", token: token);
        Assert.Empty(schedule.GetProperty("shifts").EnumerateArray());
        var removed = Assert.Single(schedule.GetProperty("changes").EnumerateArray());
        Assert.Equal("Removed", removed.GetProperty("kind").GetString());
        Assert.Equal(shift.GetProperty("start").GetString(), removed.GetProperty("start").GetString());
        Assert.Equal("Day", removed.GetProperty("shiftType").GetString());
        Assert.Equal("A", removed.GetProperty("duty").GetString());
        Assert.False(removed.TryGetProperty("shiftKey", out _));
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        Assert.True(await context.Assignments.AnyAsync(assignment => assignment.ShiftRequirement.Shift.ScheduleVersion.WeekStart == week
            && assignment.ShiftRequirement.Shift.ScheduleVersion.Version == 1));
    }

    [Fact]
    public async Task UpdateShift_PreservesRetainedAssignmentsAndRemovesDeletedDutyAssignments()
    {
        var week = Week(17);
        await EnsureDutyBAsync();
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002", dutyCode: "B");
        await CreateDraftAsync(week);
        var shift = await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/shifts",
            ShiftBody(At(week, 0, 8), At(week, 0, 20), ("A", 1), ("B", 1)), HttpStatusCode.Created);
        var retained = await AssignAsync(shift, "G001");
        var removed = await AssignAsync(shift, "G002", "B");
        var updated = await JsonAsync(HttpMethod.Put, $"/api/shifts/{shift.GetProperty("id").GetInt32()}",
            ShiftBody(At(week, 0, 8), At(week, 0, 20), ("A", 2)));

        Assert.Equal(shift.GetProperty("shiftKey").GetGuid(), updated.GetProperty("shiftKey").GetGuid());
        var requirement = Assert.Single(updated.GetProperty("requirements").EnumerateArray());
        Assert.Equal(1, requirement.GetProperty("open").GetInt32());
        Assert.Equal(retained.GetProperty("id").GetInt32(), Assert.Single(requirement.GetProperty("assignments").EnumerateArray()).GetProperty("id").GetInt32());
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        Assert.False(await context.Assignments.AnyAsync(assignment => assignment.Id == removed.GetProperty("id").GetInt32()));

        var withNewDuty = await JsonAsync(HttpMethod.Put, $"/api/shifts/{shift.GetProperty("id").GetInt32()}",
            ShiftBody(At(week, 0, 8), At(week, 0, 20), ("B", 1), ("A", 2)));
        Assert.Equal(new[] { "A", "B" }, withNewDuty.GetProperty("requirements").EnumerateArray()
            .Select(requirement => requirement.GetProperty("duty").GetString()).ToArray());
    }

    [Fact]
    public async Task UpdateShift_LowerCapacityAndOverlappingTimeAreRejectedWithoutSaving()
    {
        var week = Week(18);
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G002");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week, required: 2);
        await AssignAsync(shift, "G002");
        await AssignAsync(shift, "G001");
        var other = await CreateShiftAsync(week, start: At(week, 1, 8), end: At(week, 1, 20));
        await AssignAsync(other);
        var path = $"/api/shifts/{shift.GetProperty("id").GetInt32()}";
        var capacityError = await ErrorAsync(await SendAsync(HttpMethod.Put, path,
            ShiftBody(At(week, 0, 8), At(week, 0, 20))), HttpStatusCode.BadRequest, "VALIDATION", "requirements");
        Assert.Equal("Atanmış kişi sayısından az olamaz.", capacityError.GetProperty("fields").GetProperty("requirements").GetString());
        var overlap = await ErrorAsync(await SendAsync(HttpMethod.Put, path,
            ShiftBody(At(week, 1, 7), At(week, 1, 19), ("A", 2))), HttpStatusCode.Conflict, "RULE_VIOLATION");
        Assert.Contains(overlap.GetProperty("reasons").EnumerateArray(), reason => reason.GetProperty("code").GetString() == "OVERLAP");
        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        var unchanged = draft.GetProperty("shifts").EnumerateArray().First();
        Assert.Equal(shift.GetProperty("start").GetString(), unchanged.GetProperty("start").GetString());
        Assert.Equal(new[] { "G001", "G002" }, Assert.Single(unchanged.GetProperty("requirements").EnumerateArray())
            .GetProperty("assignments").EnumerateArray().Select(assignment => assignment.GetProperty("employeeCode").GetString()).ToArray());
    }

    [Fact]
    public async Task UpdateShift_ValidTimeChangeExcludesItsOwnAssignmentAndReportsBothChanges()
    {
        var week = Week(19);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        await AssignAsync(shift);
        await PublishAsync(week);
        var draft = await CreateDraftAsync(week);
        var copy = Assert.Single(draft.GetProperty("shifts").EnumerateArray());
        await JsonAsync(HttpMethod.Put, $"/api/shifts/{copy.GetProperty("id").GetInt32()}", ShiftBody(At(week, 0, 9), At(week, 0, 21)));
        await PublishAsync(week);

        var token = await LoginAsync("G001", AuthWebApplicationFactory.EmployeePassword);
        var schedule = await JsonAsync(HttpMethod.Get, $"/api/me/schedule?weekStart={week:yyyy-MM-dd}", token: token);
        var changes = schedule.GetProperty("changes").EnumerateArray().ToArray();
        Assert.Equal(2, changes.Length);
        Assert.Contains(changes, change => change.GetProperty("kind").GetString() == "Removed" && change.GetProperty("start").GetDateTime() == At(week, 0, 8));
        Assert.Contains(changes, change => change.GetProperty("kind").GetString() == "Added" && change.GetProperty("start").GetDateTime() == At(week, 0, 9));
    }

    [Fact]
    public async Task Assignment_AnotherDutyInSameShiftIsStillAnOverlap()
    {
        var week = Week(20);
        await EnsureDutyBAsync();
        await PrepareEmployeeAsync("G001");
        await PrepareEmployeeAsync("G001", dutyCode: "B");
        await CreateDraftAsync(week);
        var shift = await JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/shifts",
            ShiftBody(At(week, 0, 8), At(week, 0, 20), ("A", 1), ("B", 1)), HttpStatusCode.Created);
        await AssignAsync(shift);
        var error = await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/shifts/{shift.GetProperty("id").GetInt32()}/assignments",
            new { employeeId = await UserIdAsync("G001"), duty = "B" }), HttpStatusCode.Conflict, "RULE_VIOLATION");
        Assert.Contains(error.GetProperty("reasons").EnumerateArray(), reason => reason.GetProperty("code").GetString() == "OVERLAP");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public async Task Assignment_ConsidersLatestPublishedNeighborAndAllowsTouchingBoundary(int direction)
    {
        var week = Week(direction < 0 ? 21 : 22);
        var neighboringWeek = week.AddDays(direction * 7);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(neighboringWeek);
        var neighborStart = direction < 0 ? At(week, -1, 20) : At(week, 7, 7);
        var neighborEnd = direction < 0 ? At(week, 0, 8) : At(week, 7, 19);
        var neighbor = await CreateShiftAsync(neighboringWeek, start: neighborStart, end: neighborEnd);
        await AssignAsync(neighbor);
        await PublishAsync(neighboringWeek);
        await CreateDraftAsync(week);
        var start = direction < 0 ? At(week, 0, 7) : At(week, 6, 20);
        var end = direction < 0 ? At(week, 0, 20) : At(week, 7, 8);
        var shift = await CreateShiftAsync(week, start: start, end: end);
        var error = await ErrorAsync(await SendAsync(HttpMethod.Post, $"/api/shifts/{shift.GetProperty("id").GetInt32()}/assignments",
            new { employeeId = await UserIdAsync("G001"), duty = "A" }), HttpStatusCode.Conflict, "RULE_VIOLATION");
        Assert.Contains(error.GetProperty("reasons").EnumerateArray(), reason => reason.GetProperty("code").GetString() == "OVERLAP");

        var touchingStart = direction < 0 ? At(week, 0, 8) : start;
        var touchingEnd = direction < 0 ? end : At(week, 7, 7);
        var updated = await JsonAsync(HttpMethod.Put, $"/api/shifts/{shift.GetProperty("id").GetInt32()}", ShiftBody(touchingStart, touchingEnd));
        await AssignAsync(updated);
    }

    [Fact]
    public async Task DeleteShift_RemovesItsRequirementsAndAssignmentsAndMissingRecordsReturn404()
    {
        var week = Week(23);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        var assignment = await AssignAsync(shift);
        var path = $"/api/shifts/{shift.GetProperty("id").GetInt32()}";
        await JsonAsync(HttpMethod.Delete, path, expected: HttpStatusCode.NoContent);
        await ErrorAsync(await SendAsync(HttpMethod.Delete, path), HttpStatusCode.NotFound, "NOT_FOUND");
        await ErrorAsync(await SendAsync(HttpMethod.Delete, $"/api/assignments/{assignment.GetProperty("id").GetInt32()}"), HttpStatusCode.NotFound, "NOT_FOUND");
        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        Assert.Empty(draft.GetProperty("shifts").EnumerateArray());
        Assert.Equal(0, draft.GetProperty("totalOpen").GetInt32());
    }

    [Fact]
    public async Task Authorization_MissingTokenIs401AndManagerCannotReadEmployeeSchedule()
    {
        using var anonymous = await client.GetAsync($"/api/weeks/{Week(24):yyyy-MM-dd}/draft");
        await ErrorAsync(anonymous, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        await ErrorAsync(await SendAsync(HttpMethod.Get, $"/api/me/schedule?weekStart={Week(24):yyyy-MM-dd}"), HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    [Fact]
    public async Task Publish_NotifiesAfterCommitAndObserverFailureDoesNotUndoPublication()
    {
        var week = Week(25);
        await CreateDraftAsync(week);
        var observedVersions = new List<int>();
        var firstObserver = new CallbackObserver(async published =>
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<DataContext>();
            var saved = await context.ScheduleVersions.SingleAsync(version => version.WeekStart == week);
            Assert.Equal(ScheduleStatus.Published, saved.Status);
            Assert.Equal(published.Version, saved.Version);
            observedVersions.Add(published.Version);
            throw new InvalidOperationException("Test gözlemcisi hata verdi.");
        });
        var secondObserver = new CallbackObserver(published =>
        {
            observedVersions.Add(published.Version);
            return Task.CompletedTask;
        });
        await using var observedFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<IScheduleObserver>(firstObserver);
            services.AddSingleton<IScheduleObserver>(secondObserver);
        }));
        using var observedClient = observedFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword));
        request.Content = JsonContent.Create(new { acknowledgeGaps = false });
        using var response = await observedClient.SendAsync(request);
        var result = await ReadAsync(response, HttpStatusCode.OK);

        Assert.Equal(1, result.GetProperty("version").GetInt32());
        Assert.Equal(new[] { 1, 1 }, observedVersions);
        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published");
        Assert.Equal(1, published.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Publish_ConcurrentVersionCollisionReturnsStaleWithoutNotifyingOrChangingDraft()
    {
        var week = Week(26);
        await CreateDraftAsync(week);
        var interceptor = new BeforePublicationInterceptor(async draft =>
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<DataContext>();
            context.ScheduleVersions.Add(new ScheduleVersion
            {
                WeekStart = draft.WeekStart,
                Version = draft.Version,
                Status = ScheduleStatus.Published,
                CreatedAt = DateTime.UtcNow,
                PublishedAt = DateTime.UtcNow,
                PublishedById = draft.PublishedById
            });
            await context.SaveChangesAsync();
        });
        var notificationCount = 0;
        var observer = new CallbackObserver(_ =>
        {
            notificationCount++;
            return Task.CompletedTask;
        });
        await using var collidingFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddDbContext<DataContext>(options => options.AddInterceptors(interceptor));
            services.AddSingleton<IScheduleObserver>(observer);
        }));
        using var collidingClient = collidingFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword));
        request.Content = JsonContent.Create(new { acknowledgeGaps = false });
        await ErrorAsync(await collidingClient.SendAsync(request), HttpStatusCode.Conflict, "STALE_DRAFT");

        Assert.Equal(0, notificationCount);
        var draft = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/draft");
        Assert.Equal("Draft", draft.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, draft.GetProperty("version").ValueKind);
        Assert.True(draft.GetProperty("isStale").GetBoolean());
    }

    [Fact]
    public async Task Publish_TwoRequestsReadSameDraft_OnlyOnePublishes()
    {
        var week = Week(27);
        await PrepareEmployeeAsync("G001");
        await CreateDraftAsync(week);
        var shift = await CreateShiftAsync(week);
        var assignment = await AssignAsync(shift);
        var interceptor = new BeforePublicationInterceptor(async _ => await PublishAsync(week));
        await using var overlappingFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddDbContext<DataContext>(options => options.AddInterceptors(interceptor))));
        using var overlappingClient = overlappingFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("Y001", AuthWebApplicationFactory.ManagerPassword));
        request.Content = JsonContent.Create(new { acknowledgeGaps = false });

        await ErrorAsync(await overlappingClient.SendAsync(request), HttpStatusCode.Conflict, "STALE_DRAFT");

        var published = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/published");
        var publishedShift = Assert.Single(published.GetProperty("shifts").EnumerateArray());
        Assert.Equal(shift.GetProperty("id").GetInt32(), publishedShift.GetProperty("id").GetInt32());
        Assert.Equal(assignment.GetProperty("id").GetInt32(), Assert.Single(Assert.Single(publishedShift.GetProperty("requirements").EnumerateArray())
            .GetProperty("assignments").EnumerateArray()).GetProperty("id").GetInt32());
        var versions = await JsonAsync(HttpMethod.Get, $"/api/weeks/{week:yyyy-MM-dd}/versions");
        Assert.Equal(1, Assert.Single(versions.EnumerateArray()).GetProperty("version").GetInt32());
    }

    private Task<JsonElement> CreateDraftAsync(DateOnly week, object? payload = null) =>
        JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/draft", payload, HttpStatusCode.Created);

    private Task<JsonElement> PublishAsync(DateOnly week, bool acknowledgeGaps = false) =>
        JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/publish", new { acknowledgeGaps });

    private Task<JsonElement> CreateShiftAsync(DateOnly week, int required = 1, DateTime? start = null, DateTime? end = null) =>
        JsonAsync(HttpMethod.Post, $"/api/weeks/{week:yyyy-MM-dd}/shifts", ShiftBody(start ?? At(week, 0, 8), end ?? At(week, 0, 20), ("A", required)), HttpStatusCode.Created);

    private async Task<JsonElement> AssignAsync(JsonElement shift, string code = "G001", string duty = "A") =>
        await JsonAsync(HttpMethod.Post, $"/api/shifts/{shift.GetProperty("id").GetInt32()}/assignments",
            new { employeeId = await UserIdAsync(code), duty }, HttpStatusCode.Created);

    private async Task CreateRevisionAsync(DateOnly week)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var service = scope.ServiceProvider.GetRequiredService<IScheduleRevisionService>();
        var managerId = await context.Users.Where(user => user.Code == "Y001").Select(user => user.Id).SingleAsync();
        await service.CreateRevisionAsync(week, managerId);
        await context.SaveChangesAsync();
    }

    private async Task PrepareEmployeeAsync(string code, bool qualified = true, string dutyCode = "A")
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var employee = await context.Users.SingleAsync(user => user.Code == code);
        var dutyId = await context.Duties.Where(duty => duty.Code == dutyCode).Select(duty => duty.Id).SingleAsync();
        if (qualified && !await context.UserDuties.AnyAsync(userDuty => userDuty.UserId == employee.Id && userDuty.DutyId == dutyId))
        {
            context.UserDuties.Add(new UserDuty { UserId = employee.Id, DutyId = dutyId });
        }
        else if (!qualified)
        {
            var existing = await context.UserDuties.SingleOrDefaultAsync(userDuty => userDuty.UserId == employee.Id && userDuty.DutyId == dutyId);
            if (existing is not null)
            {
                context.UserDuties.Remove(existing);
            }
        }

        await context.SaveChangesAsync();
    }

    private async Task EnsureDutyBAsync()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        if (!await context.Duties.AnyAsync(duty => duty.Code == "B"))
        {
            context.Duties.Add(new Duty { Code = "B", Name = "Devriye" });
            await context.SaveChangesAsync();
        }
    }

    private async Task<int> UserIdAsync(string code)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        return await context.Users.Where(user => user.Code == code).Select(user => user.Id).SingleAsync();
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
        HttpStatusCode expected = HttpStatusCode.OK,
        string? token = null)
    {
        using var response = await SendAsync(method, path, payload, token);
        return await ReadAsync(response, expected);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Beklenen: {expected}; gelen: {response.StatusCode}; gövde: {body}");
        if (expected == HttpStatusCode.NoContent)
        {
            Assert.Empty(body);
            return default;
        }

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        return document.RootElement.Clone();
    }

    private static async Task<JsonElement> ErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code, string? field = null)
    {
        using (response)
        {
            var error = await ReadAsync(response, status);
            Assert.Equal(code, error.GetProperty("code").GetString());
            if (field is not null)
            {
                Assert.True(error.GetProperty("fields").TryGetProperty(field, out _), $"Alan bulunamadı: {field}; gövde: {error}");
            }

            return error;
        }
    }

    private static object ShiftBody(DateTime start, DateTime end, params (string Duty, int Required)[] requirements)
    {
        var requestedRequirements = requirements.Length == 0 ? [(Duty: "A", Required: 1)] : requirements;
        return new
        {
            start,
            end,
            shiftType = start.Hour >= 20 ? "Night" : "Day",
            requirements = requestedRequirements.Select(requirement => new { duty = requirement.Duty, required = requirement.Required }).ToArray()
        };
    }

    private static DateOnly Week(int index) => new DateOnly(2027, 1, 4).AddDays(index * 28);
    private static DateTime At(DateOnly week, int day, int hour) => week.AddDays(day).ToDateTime(new TimeOnly(hour, 0));

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    private sealed class CallbackObserver(Func<SchedulePublished, Task> callback) : IScheduleObserver
    {
        public Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default) =>
            callback(Assert.IsType<SchedulePublished>(scheduleEvent));
    }

    private sealed class BeforePublicationInterceptor(Func<ScheduleVersion, Task> callback) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var draft = eventData.Context!.ChangeTracker.Entries<ScheduleVersion>()
                .SingleOrDefault(entry => (entry.State == EntityState.Added || entry.State == EntityState.Modified)
                    && entry.Entity.Status == ScheduleStatus.Published);
            if (draft is not null)
            {
                await callback(draft.Entity);
            }

            return result;
        }
    }
}
