using System.ComponentModel.DataAnnotations;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record CreateDraftRequest(bool SuggestFromCycle = false);

public sealed record ShiftRequest(
    [Required(ErrorMessage = "Başlangıç zorunludur.")] DateTime? Start,
    [Required(ErrorMessage = "Bitiş zorunludur.")] DateTime? End,
    [Required(ErrorMessage = "Vardiya türü zorunludur.")]
    [EnumDataType(typeof(ShiftType), ErrorMessage = "Vardiya türü geçersiz.")]
    ShiftType? ShiftType,
    IReadOnlyList<ShiftRequirementRequest?>? Requirements);

public sealed record ShiftRequirementRequest(string Duty, int Required);

public sealed record CreateAssignmentRequest(int EmployeeId, string Duty);

public sealed record PublishScheduleRequest(bool AcknowledgeGaps);

public sealed record ScheduleDto(
    DateOnly WeekStart,
    ScheduleStatus Status,
    int? Version,
    int? BasedOnVersion,
    bool IsStale,
    DateTime? PublishedAt,
    int TotalOpen,
    IReadOnlyList<ShiftDto> Shifts);

public sealed record ShiftDto(
    int Id,
    Guid ShiftKey,
    DateTime Start,
    DateTime End,
    ShiftType ShiftType,
    IReadOnlyList<ShiftRequirementDto> Requirements);

public sealed record ShiftRequirementDto(
    string Duty,
    int Required,
    int Assigned,
    int Open,
    IReadOnlyList<AssignmentDto> Assignments);

public sealed record AssignmentDto(int Id, int EmployeeId, string EmployeeCode, string FullName);

public sealed record PublishedScheduleDto(int Version, DateTime PublishedAt);

public sealed record ScheduleVersionDto(int Version, DateTime PublishedAt, string PublishedBy);

public sealed record MyScheduleDto(
    DateOnly WeekStart,
    int? Version,
    DateTime? PublishedAt,
    IReadOnlyList<MyShiftDto> Shifts,
    IReadOnlyList<ScheduleChangeDto> Changes);

public sealed record MyShiftDto(Guid ShiftKey, DateTime Start, DateTime End, ShiftType ShiftType, string Duty);

public sealed record ScheduleChangeDto(string Kind, DateTime Start, DateTime End, ShiftType ShiftType, string Duty);
