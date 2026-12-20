using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Rules;

public sealed class ApprovedLeaveRule : IAssignmentRule
{
    public IEnumerable<RuleViolation> Check(AssignmentRuleContext context)
    {
        var shift = context.Check.Shift;
        var isOnLeave = context.Employee.ApprovedLeaves.Any(
            leave => shift.Start < leave.End && leave.Start < shift.End);
        if (isOnLeave)
        {
            yield return new RuleViolation("ON_LEAVE", "Bu saatlerde onaylı izni var.");
        }
    }
}
