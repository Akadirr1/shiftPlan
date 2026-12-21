using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class NotificationRepository(DataContext context) : INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> GetForUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await context.Notifications.AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt).ThenByDescending(notification => notification.Id)
            .ToListAsync(cancellationToken);

    public Task<Notification?> FindForUserAsync(int id, int userId, CancellationToken cancellationToken = default) =>
        context.Notifications.SingleOrDefaultAsync(
            notification => notification.Id == id && notification.UserId == userId,
            cancellationToken);

    public async Task<IReadOnlyList<AssignedShift>> GetAssignedShiftsAsync(
        DateOnly weekStart,
        int version,
        CancellationToken cancellationToken = default) =>
        await context.Assignments
            .Where(assignment => assignment.ShiftRequirement.Shift.ScheduleVersion.WeekStart == weekStart
                && assignment.ShiftRequirement.Shift.ScheduleVersion.Version == version)
            .Select(assignment => new AssignedShift(
                assignment.UserId,
                assignment.ShiftRequirement.Shift.ShiftKey,
                assignment.ShiftRequirement.Shift.Start,
                assignment.ShiftRequirement.Shift.End,
                assignment.ShiftRequirement.DutyId))
            .ToListAsync(cancellationToken);

    public void Add(Notification notification) => context.Notifications.Add(notification);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
