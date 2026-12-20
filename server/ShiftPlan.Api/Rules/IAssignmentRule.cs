using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Rules;

/// <summary>
/// Strategy: her kural ayrı sınıftır. Kural hata fırlatmaz, engelleri liste olarak döner.
/// </summary>
public interface IAssignmentRule
{
    IEnumerable<RuleViolation> Check(AssignmentRuleContext context);
}

public record AssignmentRuleContext(
    AssignmentCheck Check,
    string DutyCode,
    EmployeeAvailability Employee);
