using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IRequestRepository
{
    Task<IReadOnlyList<Request>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Request>> GetAllAsync(RequestStatus? status, CancellationToken cancellationToken = default);
    Task<Request?> FindAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsPendingAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasPendingLeaveAsync(int userId, DateTime start, DateTime end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Aynı iki vardiyanın takası karşı taraftan istenmişse o da aynı talep sayılır.
    /// </summary>
    Task<bool> HasPendingSwapAsync(Request swap, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kişinin [start, end) ile kesişen vardiyası olan haftaları, haftaların son yayımlanmış sürümlerine göre döner.
    /// </summary>
    Task<IReadOnlyList<DateOnly>> GetAssignedWeeksAsync(int userId, DateTime start, DateTime end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vardiyaların bütün yayımlanmış sürümlerdeki kayıtlarını yeniden eskiye döner.
    /// </summary>
    Task<IReadOnlyList<Shift>> GetPublishedShiftsAsync(IReadOnlyList<Guid> shiftKeys, CancellationToken cancellationToken = default);

    void Add(Request request);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
