using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

/// <summary>
/// Aralık sorguları [from, to) ile kesişen kayıtları kırpmadan döner.
/// </summary>
public interface IAvailabilityRepository
{
    Task<IReadOnlyList<Availability>> GetForUserAsync(int userId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeRange>> GetApprovedLeavesAsync(int userId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<bool> OverlapsAsync(int userId, DateTime start, DateTime end, CancellationToken cancellationToken = default);
    Task<Availability?> FindForUserAsync(int id, int userId, CancellationToken cancellationToken = default);
    void Add(Availability availability);
    void Remove(Availability availability);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
