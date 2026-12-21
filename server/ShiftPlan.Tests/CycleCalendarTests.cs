using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public sealed class CycleCalendarTests
{
    // 20 Aralık 2026 pazar.
    [Theory]
    [InlineData("2026-12-20", true)]
    [InlineData("2026-12-21", true)]
    [InlineData("2026-12-22", false)]
    [InlineData("2026-12-23", false)]
    [InlineData("2026-12-24", true)]
    [InlineData("2026-12-27", false)]
    [InlineData("2026-12-28", true)]
    [InlineData("2026-12-29", true)]
    [InlineData("2026-12-30", false)]
    [InlineData("2026-12-19", false)]
    public void IsWorkDay_CycleStartsOnSunday_ContinuesAcrossWeeks(string day, bool expected)
    {
        Assert.Equal(expected, CycleCalendar.IsWorkDay(new DateOnly(2026, 12, 20), DateOnly.Parse(day)));
    }
}
