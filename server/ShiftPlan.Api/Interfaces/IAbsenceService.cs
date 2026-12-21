using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IAbsenceService
{
    Task<ReportedAbsenceDto> ReportAsync(CreateAbsenceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AbsenceDto>> GetAllAsync(AbsenceStatus? status, CancellationToken cancellationToken = default);
    Task<AbsenceDecisionDto> VerifyAsync(int id, VerifyAbsenceRequest request, CancellationToken cancellationToken = default);
}
