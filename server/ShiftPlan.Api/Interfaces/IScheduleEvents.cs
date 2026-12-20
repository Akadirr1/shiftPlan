using ShiftPlan.Api.Events;

namespace ShiftPlan.Api.Interfaces;

public interface IScheduleEvents
{
    /// <summary>
    /// Kayıt tamamlandıktan sonra çağrılır; bir gözlemcinin hatası kaydı geri almaz ve diğer gözlemcileri durdurmaz.
    /// </summary>
    Task PublishAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default);
}
