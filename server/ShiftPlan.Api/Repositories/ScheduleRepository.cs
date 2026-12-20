using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class ScheduleRepository(DataContext context) : IScheduleRepository
{
    public Task<ScheduleVersion?> GetDraftAsync(DateOnly weekStart, CancellationToken cancellationToken = default) =>
        WithScheduleDetails()
            .Where(version => version.WeekStart == weekStart && version.Status == ScheduleStatus.Draft)
            .OrderByDescending(version => version.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ScheduleVersion?> GetLatestPublishedAsync(DateOnly weekStart, CancellationToken cancellationToken = default) =>
        WithScheduleDetails()
            .Where(version => version.WeekStart == weekStart && version.Status == ScheduleStatus.Published)
            .OrderByDescending(version => version.Version)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ScheduleVersion?> GetPreviousPublishedAsync(
        DateOnly weekStart,
        int version,
        CancellationToken cancellationToken = default) =>
        WithScheduleDetails()
            .Where(schedule => schedule.WeekStart == weekStart
                && schedule.Status == ScheduleStatus.Published && schedule.Version < version)
            .OrderByDescending(schedule => schedule.Version)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ScheduleVersion>> GetPublishedVersionsAsync(
        DateOnly weekStart,
        CancellationToken cancellationToken = default) =>
        await context.ScheduleVersions.AsNoTracking()
            .Include(version => version.PublishedBy)
            .Where(version => version.WeekStart == weekStart && version.Status == ScheduleStatus.Published)
            .OrderByDescending(version => version.Version)
            .ToListAsync(cancellationToken);

    public Task<int?> GetLatestPublishedVersionAsync(DateOnly weekStart, CancellationToken cancellationToken = default) =>
        context.ScheduleVersions
            .Where(version => version.WeekStart == weekStart && version.Status == ScheduleStatus.Published)
            .MaxAsync(version => version.Version, cancellationToken);

    public Task<Shift?> FindShiftAsync(int id, CancellationToken cancellationToken = default) =>
        context.Shifts
            .Include(shift => shift.ScheduleVersion)
            .Include(shift => shift.Requirements).ThenInclude(requirement => requirement.Duty)
            .Include(shift => shift.Requirements).ThenInclude(requirement => requirement.Assignments)
                .ThenInclude(assignment => assignment.User)
            .AsSplitQuery()
            .SingleOrDefaultAsync(shift => shift.Id == id, cancellationToken);

    public Task<Assignment?> FindAssignmentAsync(int id, CancellationToken cancellationToken = default) =>
        context.Assignments
            .Include(assignment => assignment.ShiftRequirement)
                .ThenInclude(requirement => requirement.Shift).ThenInclude(shift => shift.ScheduleVersion)
            .SingleOrDefaultAsync(assignment => assignment.Id == id, cancellationToken);

    public Task<User?> FindUserAsync(int id, CancellationToken cancellationToken = default) =>
        context.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public void Add(ScheduleVersion version) => context.ScheduleVersions.Add(version);
    public void Add(Shift shift) => context.Shifts.Add(shift);
    public void Add(Assignment assignment) => context.Assignments.Add(assignment);
    public void Remove(ScheduleVersion version) => context.ScheduleVersions.Remove(version);
    public void Remove(Shift shift) => context.Shifts.Remove(shift);
    public void Remove(ShiftRequirement requirement) => context.ShiftRequirements.Remove(requirement);
    public void Remove(Assignment assignment) => context.Assignments.Remove(assignment);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    private IQueryable<ScheduleVersion> WithScheduleDetails() =>
        context.ScheduleVersions
            .Include(version => version.Shifts).ThenInclude(shift => shift.Requirements)
                .ThenInclude(requirement => requirement.Duty)
            .Include(version => version.Shifts).ThenInclude(shift => shift.Requirements)
                .ThenInclude(requirement => requirement.Assignments).ThenInclude(assignment => assignment.User)
            .AsSplitQuery();
}
