using System.Globalization;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Api.Rules;

public sealed class WeeklyLimitRule(
    int weeklyMaxHours,
    IWorkHoursCalculator workHoursCalculator) : IAssignmentRule
{
    public IEnumerable<RuleViolation> Check(AssignmentRuleContext context)
    {
        var shift = context.Check.Shift;
        var shifts = context.Check.OtherShifts.Append(shift).ToArray();
        var firstWeek = WorkHoursCalculator.WeekStartOf(shift.Start);
        var lastWeek = WorkHoursCalculator.WeekStartOf(shift.End.AddTicks(-1));

        for (var weekStart = firstWeek; weekStart <= lastWeek; weekStart = weekStart.AddDays(7))
        {
            var totalHours = workHoursCalculator.HoursBetween(shifts, weekStart, weekStart.AddDays(7));
            if (totalHours > weeklyMaxHours)
            {
                var week = weekStart.ToString("dd.MM", CultureInfo.InvariantCulture);
                var hours = totalHours.ToString("0.##", CultureInfo.InvariantCulture);
                var limit = weeklyMaxHours.ToString(CultureInfo.InvariantCulture);
                yield return new RuleViolation(
                    "WEEKLY_LIMIT",
                    $"{week} haftasında {hours} saat olur, üst sınır {limit} saat.");
            }
        }
    }
}
