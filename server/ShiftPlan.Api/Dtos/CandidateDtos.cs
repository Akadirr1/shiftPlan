namespace ShiftPlan.Api.Dtos;

public sealed record CandidateListDto(IReadOnlyList<CandidateDto> Candidates, IReadOnlyList<ExcludedCandidateDto> Excluded);

public sealed record CandidateDto(
    int EmployeeId,
    string EmployeeCode,
    string FullName,
    double PlannedHours,
    double TargetHours,
    double RemainingHours,
    int NightShifts);

public sealed record ExcludedCandidateDto(
    int EmployeeId,
    string EmployeeCode,
    string FullName,
    IReadOnlyList<ErrorReason> Reasons);

public sealed record CreateBackupRequest(Guid? ShiftKey, string? Duty, int? EmployeeId);

public sealed record BackupDto(int Version, int RemainingOpen);
