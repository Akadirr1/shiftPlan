using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface IScheduleService
{
    Task<ScheduleDto> GetDraftAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<ScheduleDto> CreateDraftAsync(DateOnly weekStart, CreateDraftRequest request, CancellationToken cancellationToken = default);
    Task<ShiftDto> CreateShiftAsync(DateOnly weekStart, ShiftRequest request, CancellationToken cancellationToken = default);
    Task<ShiftDto> UpdateShiftAsync(int id, ShiftRequest request, CancellationToken cancellationToken = default);
    Task DeleteShiftAsync(int id, CancellationToken cancellationToken = default);
    Task<AssignmentDto> CreateAssignmentAsync(int shiftId, CreateAssignmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAssignmentAsync(int id, CancellationToken cancellationToken = default);
    Task<PublishedScheduleDto> PublishAsync(DateOnly weekStart, PublishScheduleRequest request, CancellationToken cancellationToken = default);
    Task<ScheduleDto> GetPublishedAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleVersionDto>> GetVersionsAsync(DateOnly weekStart, CancellationToken cancellationToken = default);
    Task<MyScheduleDto> GetMyScheduleAsync(DateOnly? weekStart, CancellationToken cancellationToken = default);
}
