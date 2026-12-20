using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Rules;

public sealed class AvailabilityRule : IAssignmentRule
{
    public IEnumerable<RuleViolation> Check(AssignmentRuleContext context)
    {
        if (context.Employee.Available.Count == 0)
        {
            yield return new RuleViolation("NO_AVAILABILITY_RECORD", "Bu hafta için müsaitlik girilmemiş.");
            yield break;
        }

        var mergedRanges = new List<TimeRange>();
        foreach (var range in context.Employee.Available.OrderBy(range => range.Start))
        {
            if (mergedRanges.Count == 0 || range.Start > mergedRanges[^1].End)
            {
                mergedRanges.Add(range);
            }
            else if (range.End > mergedRanges[^1].End)
            {
                mergedRanges[^1] = new TimeRange(mergedRanges[^1].Start, range.End);
            }
        }

        var shift = context.Check.Shift;
        var isCovered = mergedRanges.Any(range => range.Start <= shift.Start && range.End >= shift.End);
        if (!isCovered)
        {
            yield return new RuleViolation("NOT_AVAILABLE", "Müsait olduğu saatlerin dışında.");
        }
    }
}
