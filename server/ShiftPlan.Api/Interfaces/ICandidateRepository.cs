using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface ICandidateRepository
{
    Task<IReadOnlyList<User>> GetActiveEmployeesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Shift>> GetVersionShiftsAsync(int scheduleVersionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Shift>> GetLatestPublishedShiftsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
