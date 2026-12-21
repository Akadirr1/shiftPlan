using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IRequestImpactAnalyzer
{
    /// <summary>
    /// Talep onaylanırsa güncel planda ne değişeceğini hesaplar; hiçbir kaydı değiştirmez.
    /// </summary>
    Task<RequestImpact> AnalyzeAsync(Request request, CancellationToken cancellationToken = default);
}

public record RequestImpact(
    IReadOnlyList<AssignmentChange> Changes,
    IReadOnlyList<EmployeeHoursDto> Hours,
    IReadOnlyList<RequestIssueDto> Issues);

/// <summary>
/// NewEmployee boşsa atama kalkar, doluysa yer o kişiye geçer.
/// </summary>
public record AssignmentChange(
    ScheduleVersion Plan,
    Shift Shift,
    ShiftRequirement Requirement,
    User CurrentEmployee,
    User? NewEmployee);
