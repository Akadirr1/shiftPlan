using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Services;

public sealed class WorkHoursCalculator : IWorkHoursCalculator
{
    public double HoursBetween(IEnumerable<TimeRange> shifts, DateTime from, DateTime to)
    {
        double totalHours = 0;
        foreach (var shift in shifts)
        {
            var start = shift.Start > from ? shift.Start : from;
            var end = shift.End < to ? shift.End : to;
            if (end > start)
            {
                totalHours += (end - start).TotalHours;
            }
        }

        return totalHours;
    }

    /// <summary>
    /// Hafta pazartesi 00.00'da başlar.
    /// </summary>
    public static DateTime WeekStartOf(DateTime time)
    {
        var daysSinceMonday = ((int)time.DayOfWeek + 6) % 7;
        return time.Date.AddDays(-daysSinceMonday);
    }
}
