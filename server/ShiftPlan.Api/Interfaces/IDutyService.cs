using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface IDutyService
{
    Task<IReadOnlyList<DutyDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<DutyDto> CreateAsync(DutyDto request, CancellationToken cancellationToken = default);
}
