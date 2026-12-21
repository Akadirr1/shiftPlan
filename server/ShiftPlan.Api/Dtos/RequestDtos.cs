using System.ComponentModel.DataAnnotations;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record CreateLeaveRequest(
    [Required(ErrorMessage = "Başlangıç zorunludur.")] DateTime? Start,
    [Required(ErrorMessage = "Bitiş zorunludur.")] DateTime? End);

public sealed record CreateSwapRequest(
    [Required(ErrorMessage = "Hafta başlangıcı zorunludur.")] DateOnly? WeekStart,
    [Required(ErrorMessage = "Kendi vardiyan zorunludur.")] Guid? MyShiftKey,
    [Required(ErrorMessage = "Diğer çalışan zorunludur.")] int? OtherEmployeeId,
    [Required(ErrorMessage = "Diğer vardiya zorunludur.")] Guid? OtherShiftKey);

public sealed record SwapOptionDto(
    Guid ShiftKey,
    int EmployeeId,
    string EmployeeCode,
    DateTime Start,
    DateTime End,
    ShiftType ShiftType,
    string Duty);

public sealed record SwapDto(DateOnly WeekStart, MyShiftDto? MyShift, string OtherEmployeeCode, MyShiftDto? OtherShift);

public sealed record DecisionDto(DateTime DecidedAt, string Reason);

public sealed record ManagerDecisionDto(DateTime DecidedAt, string Reason, string DecidedBy);

public sealed record MyRequestDto(
    int Id,
    RequestType RequestType,
    RequestStatus Status,
    DateTime CreatedAt,
    DateTime? Start,
    DateTime? End,
    SwapDto? Swap,
    DecisionDto? Decision);

public sealed record ManagerRequestDto(
    int Id,
    int Version,
    RequestType RequestType,
    RequestStatus Status,
    DateTime CreatedAt,
    int EmployeeId,
    string EmployeeCode,
    string FullName,
    DateTime? Start,
    DateTime? End,
    SwapDto? Swap,
    ManagerDecisionDto? Decision);
