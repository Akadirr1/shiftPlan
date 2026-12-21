using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IAbsenceRepository
{
    Task<IReadOnlyList<Absence>> GetAllAsync(AbsenceStatus? status, CancellationToken cancellationToken = default);
    Task<Absence?> FindAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int userId, DateOnly weekStart, Guid shiftKey, CancellationToken cancellationToken = default);
    Task<bool> IsVerifiedAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kişinin gelemeyeceği doğrulanmış vardiyalardan [from, to) ile kesişenlerin saatlerini döner.
    /// </summary>
    Task<IReadOnlyList<TimeRange>> GetVerifiedShiftsAsync(int userId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    void Add(Absence absence);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
