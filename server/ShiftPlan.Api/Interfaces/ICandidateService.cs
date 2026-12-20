using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface ICandidateService
{
    Task<CandidateListDto> GetCandidatesAsync(int shiftId, string? duty, CancellationToken cancellationToken = default);
    Task<BackupDto> CreateBackupAsync(DateOnly weekStart, CreateBackupRequest request, CancellationToken cancellationToken = default);
}
