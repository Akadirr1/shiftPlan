using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Rules;

// Gelemeyeceği doğrulanan kişi, boşalttığı vardiyaya yedek olarak önerilmemelidir.
public sealed class VerifiedAbsenceRule : IAssignmentRule
{
    public IEnumerable<RuleViolation> Check(AssignmentRuleContext context)
    {
        var shift = context.Check.Shift;
        var isAbsent = context.Employee.VerifiedAbsences.Any(
            absence => shift.Start < absence.End && absence.Start < shift.End);
        if (isAbsent)
        {
            yield return new RuleViolation("ABSENT", "Bu saatlerde doğrulanmış devamsızlığı var.");
        }
    }
}
