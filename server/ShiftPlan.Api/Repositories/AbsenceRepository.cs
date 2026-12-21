using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class AbsenceRepository(DataContext context) : IAbsenceRepository
{
    public async Task<IReadOnlyList<Absence>> GetAllAsync(
        AbsenceStatus? status,
        CancellationToken cancellationToken = default) =>
        await context.Absences.AsNoTracking()
            .Include(absence => absence.User)
            .Where(absence => status == null || absence.Status == status)
            .OrderByDescending(absence => absence.ReportedAt).ThenByDescending(absence => absence.Id)
            .ToListAsync(cancellationToken);

    public Task<Absence?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        context.Absences.SingleOrDefaultAsync(absence => absence.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(
        int userId,
        DateOnly weekStart,
        Guid shiftKey,
        CancellationToken cancellationToken = default) =>
        context.Absences.AnyAsync(
            absence => absence.UserId == userId && absence.WeekStart == weekStart && absence.ShiftKey == shiftKey,
            cancellationToken);

    public Task<bool> IsVerifiedAsync(int id, CancellationToken cancellationToken = default) =>
        context.Absences.AnyAsync(
            absence => absence.Id == id && absence.Status == AbsenceStatus.Verified,
            cancellationToken);

    public async Task<IReadOnlyList<TimeRange>> GetVerifiedShiftsAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default) =>
        await context.Shifts
            .Where(shift => shift.ScheduleVersion.Status == ScheduleStatus.Published
                && shift.Start < to && shift.End > from
                && context.Absences.Any(absence => absence.UserId == userId
                    && absence.Status == AbsenceStatus.Verified
                    && absence.ShiftKey == shift.ShiftKey)
                && !context.ScheduleVersions.Any(newer => newer.WeekStart == shift.ScheduleVersion.WeekStart
                    && newer.Status == ScheduleStatus.Published && newer.Version > shift.ScheduleVersion.Version))
            .OrderBy(shift => shift.Start)
            .Select(shift => new TimeRange(shift.Start, shift.End))
            .ToListAsync(cancellationToken);

    public void Add(Absence absence) => context.Absences.Add(absence);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
