using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

/// <summary>
/// Saatlerin toplandığı dönem. End hariçtir. Kural tanımlı değilse dönem seçilen haftadır ve hedef sıfırdır.
/// </summary>
public sealed record CompletionPeriod(DateTime Start, DateTime End, double TargetHours)
{
    public static CompletionPeriod From(PlanningRule? rule, DateOnly weekStart)
    {
        if (rule is null)
        {
            var start = weekStart.ToDateTime(TimeOnly.MinValue);
            return new CompletionPeriod(start, start.AddDays(7), 0);
        }

        var fullWeeks = (rule.PeriodEnd.DayNumber - rule.PeriodStart.DayNumber) / 7;
        return new CompletionPeriod(
            rule.PeriodStart.ToDateTime(TimeOnly.MinValue),
            rule.PeriodEnd.ToDateTime(TimeOnly.MinValue),
            (double)fullWeeks * rule.WeeklyTargetHours);
    }
}
