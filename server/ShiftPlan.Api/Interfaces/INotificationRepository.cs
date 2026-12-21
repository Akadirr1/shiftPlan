using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface INotificationRepository
{
    Task<IReadOnlyList<Notification>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<Notification?> FindForUserAsync(int id, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yayımlanmış bir sürümde kimin hangi vardiyada, hangi görevde olduğunu döner.
    /// </summary>
    Task<IReadOnlyList<AssignedShift>> GetAssignedShiftsAsync(DateOnly weekStart, int version, CancellationToken cancellationToken = default);

    void Add(Notification notification);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public record AssignedShift(int UserId, Guid ShiftKey, DateTime Start, DateTime End, int DutyId);
