using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IScheduleRepository
{
    Task<ScheduleVersion?> GetDraftAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<ScheduleVersion?> GetLatestPublishedAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<ScheduleVersion?> GetPreviousPublishedAsync(DateOnly weekStart, int version, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleVersion>> GetPublishedVersionsAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<int?> GetLatestPublishedVersionAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<Shift?> FindShiftAsync(int id, CancellationToken cancellationToken = default);
    Task<Assignment?> FindAssignmentAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> FindUserAsync(int id, CancellationToken cancellationToken = default);
    void Add(ScheduleVersion version);
    void Add(Shift shift);
    void Add(Assignment assignment);
    void Remove(ScheduleVersion version);
    void Remove(Shift shift);
    void Remove(ShiftRequirement requirement);
    void Remove(Assignment assignment);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
