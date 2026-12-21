using System.ComponentModel.DataAnnotations;

namespace ShiftPlan.Api.Dtos;

public sealed record AvailabilityDto(int Id, DateTime Start, DateTime End);

public sealed record CreateAvailabilityRequest(
    [Required(ErrorMessage = "Başlangıç zorunludur.")] DateTime? Start,
    [Required(ErrorMessage = "Bitiş zorunludur.")] DateTime? End);

public sealed record ApprovedLeaveDto(DateTime Start, DateTime End);

public sealed record EmployeeAvailabilityDto(
    IReadOnlyList<AvailabilityDto> Availability,
    IReadOnlyList<ApprovedLeaveDto> ApprovedLeaves);
