using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IDutyRepository
{
    Task<IReadOnlyList<Duty>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Duty?> FindByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    void Add(Duty duty);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
