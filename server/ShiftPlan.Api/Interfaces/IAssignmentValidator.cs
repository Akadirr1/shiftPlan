namespace ShiftPlan.Api.Interfaces;

public interface IAssignmentValidator
{
    /// <summary>
    /// Bütün engelleri döndürür; boş liste atamanın yapılabileceğini belirtir.
    /// </summary>
    Task<IReadOnlyList<RuleViolation>> ValidateAsync(
        AssignmentCheck check,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// OtherShifts, kişinin aynı plandaki kaydedilmemiş değişiklikleri de içerebilen diğer vardiyalarıdır.
/// </summary>
public record AssignmentCheck(
    int UserId,
    int DutyId,
    TimeRange Shift,
    IReadOnlyList<TimeRange> OtherShifts);

/// <summary>
/// Code: OVERLAP, NOT_AVAILABLE, NO_AVAILABILITY_RECORD, MISSING_SKILL, ON_LEAVE veya WEEKLY_LIMIT.
/// </summary>
public record RuleViolation(string Code, string Message);
