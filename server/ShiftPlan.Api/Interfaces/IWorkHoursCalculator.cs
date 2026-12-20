namespace ShiftPlan.Api.Interfaces;

public interface IWorkHoursCalculator
{
    /// <summary>
    /// Her vardiyayı başlangıç dahil, bitiş hariç [from, to) aralığına kırparak toplam saati hesaplar.
    /// </summary>
    double HoursBetween(IEnumerable<TimeRange> shifts, DateTime from, DateTime to);
}
