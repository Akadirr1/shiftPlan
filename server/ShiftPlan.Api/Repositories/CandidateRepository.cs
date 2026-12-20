using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class CandidateRepository(DataContext context) : ICandidateRepository
{
    public async Task<IReadOnlyList<User>> GetActiveEmployeesAsync(CancellationToken cancellationToken = default) =>
        await context.Users.AsNoTracking()
            .Where(user => user.Role == UserRole.Employee && user.IsActive)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Shift>> GetVersionShiftsAsync(
        int scheduleVersionId,
        CancellationToken cancellationToken = default) =>
        await WithAssignments()
            .Where(shift => shift.ScheduleVersionId == scheduleVersionId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Shift>> GetLatestPublishedShiftsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default) =>
        await WithAssignments()
            .Include(shift => shift.ScheduleVersion)
            .Where(shift => shift.ScheduleVersion.Status == ScheduleStatus.Published
                && shift.Start < to && shift.End > from
                && !context.ScheduleVersions.Any(newer => newer.WeekStart == shift.ScheduleVersion.WeekStart
                    && newer.Status == ScheduleStatus.Published && newer.Version > shift.ScheduleVersion.Version))
            .ToListAsync(cancellationToken);

    private IQueryable<Shift> WithAssignments() =>
        context.Shifts.AsNoTracking()
            .Include(shift => shift.Requirements).ThenInclude(requirement => requirement.Assignments)
            .AsSplitQuery();
}
