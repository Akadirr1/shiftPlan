using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<User?> FindWithDutiesAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    void Add(User user);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
