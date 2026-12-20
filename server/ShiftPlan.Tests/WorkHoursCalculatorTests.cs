using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public class WorkHoursCalculatorTests
{
    private static readonly DateTime WeekStart = new(2026, 12, 21);
    private readonly WorkHoursCalculator calculator = new();

    [Theory]
    [InlineData(0, 4)]
    [InlineData(7, 8)]
    public void HoursBetween_SundayNightShift_SplitsHoursBetweenWeeks(int dayOffset, double expectedHours)
    {
        TimeRange[] shifts = [new(WeekStart.AddDays(6).AddHours(20), WeekStart.AddDays(7).AddHours(8))];
        var from = WeekStart.AddDays(dayOffset);

        var hours = calculator.HoursBetween(shifts, from, from.AddDays(7));

        Assert.Equal(expectedHours, hours);
    }

    [Theory]
    [InlineData(-2, -1)]
    [InlineData(-1, 0)]
    [InlineData(7, 8)]
    [InlineData(8, 9)]
    public void HoursBetween_ShiftOutsideRange_ReturnsZero(int startDay, int endDay)
    {
        TimeRange[] shifts = [new(WeekStart.AddDays(startDay), WeekStart.AddDays(endDay))];

        var hours = calculator.HoursBetween(shifts, WeekStart, WeekStart.AddDays(7));

        Assert.Equal(0, hours);
    }

    [Fact]
    public void HoursBetween_EmptyShifts_ReturnsZero()
    {
        var hours = calculator.HoursBetween([], WeekStart, WeekStart.AddDays(7));

        Assert.Equal(0, hours);
    }

    [Fact]
    public void HoursBetween_DifferentShiftLengths_ReturnsTotalIncludingFractionalHours()
    {
        TimeRange[] shifts =
        [
            new(WeekStart.AddHours(8), WeekStart.AddHours(18)),
            new(WeekStart.AddDays(1).AddHours(20), WeekStart.AddDays(2).AddHours(8)),
            new(WeekStart.AddDays(3).AddHours(8), WeekStart.AddDays(3).AddHours(15.5))
        ];

        var hours = calculator.HoursBetween(shifts, WeekStart, WeekStart.AddDays(7));

        Assert.Equal(29.5, hours);
    }

    [Fact]
    public void HoursBetween_ShiftCoversRange_ClipsBothEnds()
    {
        TimeRange[] shifts = [new(WeekStart.AddDays(-1), WeekStart.AddDays(8))];

        var hours = calculator.HoursBetween(shifts, WeekStart, WeekStart.AddDays(7));

        Assert.Equal(168, hours);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 19)]
    [InlineData(6, 23)]
    [InlineData(-1, 20)]
    public void WeekStartOf_SundayOrMonday_ReturnsMondayAtMidnight(int dayOffset, int hour)
    {
        var time = WeekStart.AddDays(dayOffset).AddHours(hour);
        var expected = dayOffset < 0 ? WeekStart.AddDays(-7) : WeekStart;

        var weekStart = WorkHoursCalculator.WeekStartOf(time);

        Assert.Equal(expected, weekStart);
        Assert.Equal(DateTimeKind.Unspecified, weekStart.Kind);
    }
}
