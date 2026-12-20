using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IAuthRepository
{
    Task<User?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<User?> FindByIdWithDutiesAsync(int id, CancellationToken cancellationToken = default);
}
