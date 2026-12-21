using System.ComponentModel.DataAnnotations;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record CreateAbsenceRequest(
    [Required(ErrorMessage = "Hafta başlangıcı zorunludur.")] DateOnly? WeekStart,
    [Required(ErrorMessage = "Vardiya zorunludur.")] Guid? ShiftKey);

public sealed record VerifyAbsenceRequest(
    [Required(ErrorMessage = "Bildirim sürümü zorunludur.")] int? Version);

public sealed record ReportedAbsenceDto(int Id, AbsenceStatus Status, DateTime ReportedAt);

public sealed record AbsenceDto(
    int Id,
    int Version,
    AbsenceStatus Status,
    DateTime ReportedAt,
    int EmployeeId,
    string EmployeeCode,
    string FullName,
    DateOnly WeekStart,
    Guid ShiftKey,
    DateTime Start,
    DateTime End,
    string Duty,
    int OpenIfVerified);

public sealed record AbsenceDecisionDto(
    AbsenceStatus Status,
    IReadOnlyList<NewVersionDto> NewVersions,
    IReadOnlyList<OpenShiftDto> OpenShifts);
