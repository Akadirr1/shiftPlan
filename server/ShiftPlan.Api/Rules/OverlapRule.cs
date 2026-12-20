using System.Globalization;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Rules;

public sealed class OverlapRule : IAssignmentRule
{
    public IEnumerable<RuleViolation> Check(AssignmentRuleContext context)
    {
        var shift = context.Check.Shift;
        foreach (var otherShift in context.Check.OtherShifts)
        {
            if (shift.Start < otherShift.End && otherShift.Start < shift.End)
            {
                var start = otherShift.Start.ToString("dd.MM HH.mm", CultureInfo.InvariantCulture);
                yield return new RuleViolation("OVERLAP", $"{start} vardiyasıyla çakışıyor.");
            }
        }
    }
}
