using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Rules;

public sealed class SkillRule : IAssignmentRule
{
    public IEnumerable<RuleViolation> Check(AssignmentRuleContext context)
    {
        if (!context.Employee.DutyIds.Contains(context.Check.DutyId))
        {
            yield return new RuleViolation("MISSING_SKILL", $"{context.DutyCode} görevine yetkin değil.");
        }
    }
}
