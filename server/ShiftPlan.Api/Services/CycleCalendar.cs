namespace ShiftPlan.Api.Services;

/// <summary>
/// İki gün çalışma, iki gün tatil. Döngü başlangıç tarihinden sayıldığı için hafta değişince sıfırlanmaz.
/// </summary>
public static class CycleCalendar
{
    private const int WorkDays = 2;
    private const int CycleLength = 4;

    public static bool IsWorkDay(DateOnly cycleStart, DateOnly day)
    {
        var daysSinceStart = day.DayNumber - cycleStart.DayNumber;
        return daysSinceStart >= 0 && daysSinceStart % CycleLength < WorkDays;
    }
}
