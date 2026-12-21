using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IRequestService
{
    Task<MyRequestDto> CreateLeaveAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default);
    Task<MyRequestDto> CreateSwapAsync(CreateSwapRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SwapOptionDto>> GetSwapOptionsAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MyRequestDto>> GetMineAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ManagerRequestDto>> GetAllAsync(RequestStatus? status, CancellationToken cancellationToken = default);
}
