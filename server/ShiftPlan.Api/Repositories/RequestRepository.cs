using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class RequestRepository(DataContext context) : IRequestRepository
{
    public async Task<IReadOnlyList<Request>> GetForUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await WithPeople().AsNoTracking()
            .Where(request => request.UserId == userId)
            .OrderByDescending(request => request.CreatedAt).ThenByDescending(request => request.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Request>> GetAllAsync(
        RequestStatus? status,
        CancellationToken cancellationToken = default) =>
        await WithPeople().AsNoTracking()
            .Where(request => status == null || request.Status == status)
            .OrderByDescending(request => request.CreatedAt).ThenByDescending(request => request.Id)
            .ToListAsync(cancellationToken);

    public Task<Request?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        WithPeople().SingleOrDefaultAsync(request => request.Id == id, cancellationToken);

    public Task<bool> IsPendingAsync(int id, CancellationToken cancellationToken = default) =>
        context.Requests.AnyAsync(
            request => request.Id == id && request.Status == RequestStatus.Pending,
            cancellationToken);

    public Task<bool> HasPendingLeaveAsync(
        int userId,
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken = default) =>
        context.Requests.AnyAsync(
            request => request.UserId == userId
                && request.Type == RequestType.Leave
                && request.Status == RequestStatus.Pending
                && request.Start < end && request.End > start,
            cancellationToken);

    public Task<bool> HasPendingSwapAsync(Request swap, CancellationToken cancellationToken = default) =>
        context.Requests.AnyAsync(
            request => request.Type == RequestType.Swap
                && request.Status == RequestStatus.Pending
                && request.WeekStart == swap.WeekStart
                && ((request.UserId == swap.UserId && request.MyShiftKey == swap.MyShiftKey
                        && request.OtherUserId == swap.OtherUserId && request.OtherShiftKey == swap.OtherShiftKey)
                    || (request.UserId == swap.OtherUserId && request.MyShiftKey == swap.OtherShiftKey
                        && request.OtherUserId == swap.UserId && request.OtherShiftKey == swap.MyShiftKey)),
            cancellationToken);

    public async Task<IReadOnlyList<DateOnly>> GetAssignedWeeksAsync(
        int userId,
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken = default) =>
        await context.Shifts
            .Where(shift => shift.ScheduleVersion.Status == ScheduleStatus.Published
                && shift.Start < end && shift.End > start
                && shift.Requirements.Any(requirement =>
                    requirement.Assignments.Any(assignment => assignment.UserId == userId))
                && !context.ScheduleVersions.Any(newer => newer.WeekStart == shift.ScheduleVersion.WeekStart
                    && newer.Status == ScheduleStatus.Published && newer.Version > shift.ScheduleVersion.Version))
            .Select(shift => shift.ScheduleVersion.WeekStart)
            .Distinct()
            .OrderBy(weekStart => weekStart)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Shift>> GetPublishedShiftsAsync(
        IReadOnlyList<Guid> shiftKeys,
        CancellationToken cancellationToken = default) =>
        await context.Shifts.AsNoTracking()
            .Include(shift => shift.Requirements).ThenInclude(requirement => requirement.Duty)
            .Include(shift => shift.Requirements).ThenInclude(requirement => requirement.Assignments)
            .Where(shift => shift.ScheduleVersion.Status == ScheduleStatus.Published && shiftKeys.Contains(shift.ShiftKey))
            .OrderByDescending(shift => shift.ScheduleVersion.Version).ThenBy(shift => shift.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public void Add(Request request) => context.Requests.Add(request);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    private IQueryable<Request> WithPeople() =>
        context.Requests
            .Include(request => request.User)
            .Include(request => request.OtherUser)
            .Include(request => request.DecidedBy);
}
