using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface IAvailabilityService
{
    Task<IReadOnlyList<AvailabilityDto>> GetMineAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
    Task<AvailabilityDto> CreateMineAsync(CreateAvailabilityRequest request, CancellationToken cancellationToken = default);
    Task DeleteMineAsync(int id, CancellationToken cancellationToken = default);
    Task<EmployeeAvailabilityDto> GetForEmployeeAsync(int employeeId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
}
