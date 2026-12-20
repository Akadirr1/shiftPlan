using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Models;
using ShiftPlan.Api.Repositories;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public sealed class ScheduleRevisionServiceTests
{
    [Fact]
    public async Task CreateRevision_CopiesPublishedGraphWithoutSavingAndPreservesHistory()
    {
        using var database = new SqliteTestDatabase();
        await using var context = database.CreateContext();
        var manager = new User { Code = "Y001", FullName = "Yönetici", Role = UserRole.Manager };
        var employee = new User { Code = "G001", FullName = "Çalışan", Role = UserRole.Employee };
        var duty = new Duty { Code = "A", Name = "Giriş kontrol" };
        var weekStart = new DateOnly(2026, 12, 21);
        var published = new ScheduleVersion
        {
            WeekStart = weekStart,
            Version = 1,
            Status = ScheduleStatus.Published,
            CreatedAt = DateTime.UtcNow,
            PublishedAt = DateTime.UtcNow,
            PublishedBy = manager,
            Shifts =
            [
                new Shift
                {
                    ShiftKey = Guid.NewGuid(),
                    Start = new DateTime(2026, 12, 21, 20, 0, 0),
                    End = new DateTime(2026, 12, 22, 8, 0, 0),
                    ShiftType = ShiftType.Night,
                    Requirements =
                    [
                        new ShiftRequirement
                        {
                            Duty = duty,
                            Required = 2,
                            Assignments = [new Assignment { User = employee }]
                        }
                    ]
                }
            ]
        };
        context.ScheduleVersions.Add(published);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var repository = new ScheduleRepository(context);
        var service = new ScheduleRevisionService(repository);
        var before = DateTime.UtcNow;
        var revision = await service.CreateRevisionAsync(weekStart, manager.Id);

        Assert.Equal(2, revision.Version);
        Assert.Equal(1, revision.BasedOnVersion);
        Assert.Equal(ScheduleStatus.Published, revision.Status);
        Assert.Equal(weekStart, revision.WeekStart);
        Assert.Equal(manager.Id, revision.PublishedById);
        Assert.Equal(revision.CreatedAt, revision.PublishedAt);
        Assert.InRange(revision.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, revision.CreatedAt.Kind);
        var originalShift = Assert.Single(published.Shifts);
        var copiedShift = Assert.Single(revision.Shifts);
        Assert.NotSame(originalShift, copiedShift);
        Assert.Equal(originalShift.ShiftKey, copiedShift.ShiftKey);
        Assert.Equal(originalShift.Start, copiedShift.Start);
        Assert.Equal(originalShift.End, copiedShift.End);
        Assert.Equal(originalShift.ShiftType, copiedShift.ShiftType);
        var originalRequirement = Assert.Single(originalShift.Requirements);
        var copiedRequirement = Assert.Single(copiedShift.Requirements);
        Assert.NotSame(originalRequirement, copiedRequirement);
        Assert.Equal(originalRequirement.DutyId, copiedRequirement.DutyId);
        Assert.Equal(2, copiedRequirement.Required);
        var copiedAssignment = Assert.Single(copiedRequirement.Assignments);
        Assert.Equal(employee.Id, copiedAssignment.UserId);
        Assert.Equal(EntityState.Added, context.Entry(revision).State);

        await using (var beforeSave = database.CreateContext())
        {
            Assert.Equal(1, await beforeSave.ScheduleVersions.CountAsync());
            Assert.False(await beforeSave.ScheduleVersions.AnyAsync(version => version.Version == 2));
        }

        await repository.SaveChangesAsync();
        Assert.NotEqual(originalShift.Id, copiedShift.Id);
        Assert.NotEqual(originalRequirement.Id, copiedRequirement.Id);
        Assert.NotEqual(Assert.Single(originalRequirement.Assignments).Id, copiedAssignment.Id);
        await using var afterSave = database.CreateContext();
        Assert.Equal(new int?[] { 1, 2 }, await afterSave.ScheduleVersions.OrderBy(version => version.Version)
            .Select(version => version.Version).ToArrayAsync());
        Assert.Equal(2, await afterSave.Assignments.CountAsync());
    }

    [Fact]
    public async Task CreateRevision_CallerCanChangeAssignmentsBeforeSingleSave()
    {
        using var database = new SqliteTestDatabase();
        await using var context = database.CreateContext();
        var manager = new User { Code = "Y001", FullName = "Yönetici", Role = UserRole.Manager };
        var employee = new User { Code = "G001", FullName = "Çalışan", Role = UserRole.Employee };
        var replacement = new User { Code = "G002", FullName = "Yedek", Role = UserRole.Employee };
        context.Users.Add(replacement);
        context.ScheduleVersions.Add(new ScheduleVersion
        {
            WeekStart = new DateOnly(2026, 12, 21),
            Version = 1,
            Status = ScheduleStatus.Published,
            PublishedBy = manager,
            Shifts =
            [
                new Shift
                {
                    ShiftKey = Guid.NewGuid(),
                    Start = new DateTime(2026, 12, 21, 8, 0, 0),
                    End = new DateTime(2026, 12, 21, 20, 0, 0),
                    Requirements =
                    [
                        new ShiftRequirement
                        {
                            Duty = new Duty { Code = "A", Name = "Giriş" },
                            Required = 1,
                            Assignments = [new Assignment { User = employee }]
                        }
                    ]
                }
            ]
        });
        await context.SaveChangesAsync();

        var repository = new ScheduleRepository(context);
        var service = new ScheduleRevisionService(repository);
        var revision = await service.CreateRevisionAsync(new DateOnly(2026, 12, 21), manager.Id);
        var requirement = Assert.Single(Assert.Single(revision.Shifts).Requirements);
        requirement.Assignments.Clear();
        requirement.Assignments.Add(new Assignment { UserId = replacement.Id });
        await repository.SaveChangesAsync();

        await using var verification = database.CreateContext();
        var assignments = await verification.Assignments.OrderBy(assignment => assignment.ShiftRequirement.Shift.ScheduleVersion.Version)
            .Select(assignment => assignment.UserId).ToArrayAsync();
        Assert.Equal(new[] { employee.Id, replacement.Id }, assignments);
    }

    [Fact]
    public async Task CreateRevision_UnpublishedWeek_ReturnsNotFoundWithoutAddingVersion()
    {
        using var database = new SqliteTestDatabase();
        await using var context = database.CreateContext();
        context.ScheduleVersions.Add(new ScheduleVersion
        {
            WeekStart = new DateOnly(2026, 12, 21),
            Status = ScheduleStatus.Draft
        });
        await context.SaveChangesAsync();
        var service = new ScheduleRevisionService(new ScheduleRepository(context));

        var exception = await Assert.ThrowsAsync<ApiException>(() => service.CreateRevisionAsync(new DateOnly(2026, 12, 21), 1));

        Assert.Equal(404, exception.StatusCode);
        Assert.Equal("NOT_FOUND", exception.Code);
        Assert.Equal("Bu hafta henüz yayımlanmadı.", exception.Message);
        Assert.DoesNotContain(context.ChangeTracker.Entries(), entry => entry.State == EntityState.Added);
    }
}
