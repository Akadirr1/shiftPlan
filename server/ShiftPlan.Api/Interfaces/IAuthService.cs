using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<MeResponse> GetMeAsync(CancellationToken cancellationToken = default);
}
