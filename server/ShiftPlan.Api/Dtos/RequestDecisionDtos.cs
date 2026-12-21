using System.ComponentModel.DataAnnotations;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record DecideRequest(
    [Required(ErrorMessage = "Talep sürümü zorunludur.")] int? Version,
    [Required(ErrorMessage = "Gerekçe zorunludur.")]
    [StringLength(500, ErrorMessage = "Gerekçe en fazla 500 karakter olabilir.")]
    string Reason);

public sealed record RequestPreviewDto(
    int RequestVersion,
    bool CanApprove,
    IReadOnlyList<AffectedShiftDto> AffectedShifts,
    IReadOnlyList<EmployeeHoursDto> Hours,
    IReadOnlyList<RequestIssueDto> Issues);

public sealed record AffectedShiftDto(
    Guid ShiftKey,
    DateTime Start,
    DateTime End,
    string Duty,
    int Required,
    int AssignedBefore,
    int AssignedAfter);

public sealed record EmployeeHoursDto(string EmployeeCode, double Before, double After);

public sealed record RequestIssueDto(string EmployeeCode, string Code, string Message);

public sealed record RequestDecisionDto(
    RequestStatus Status,
    IReadOnlyList<NewVersionDto> NewVersions,
    IReadOnlyList<OpenShiftDto> OpenShifts);

public sealed record NewVersionDto(DateOnly WeekStart, int Version);

public sealed record OpenShiftDto(Guid ShiftKey, string Duty, int Open);
