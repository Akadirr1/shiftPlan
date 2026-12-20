using ShiftPlan.Api.Events;

namespace ShiftPlan.Api.Interfaces;

/// <summary>
/// Gözlemciler DI üzerinden IEnumerable&lt;IScheduleObserver&gt; olarak toplanır.
/// </summary>
public interface IScheduleObserver
{
    Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default);
}
