using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Events;

/// <summary>
/// Observer: olayı sunucu günlüğüne yazar. Olaylarda ad veya kişisel bilgi değil, yalnızca kimlik numaraları bulunur.
/// </summary>
public sealed class ActivityLogObserver(ILogger<ActivityLogObserver> logger) : IScheduleObserver
{
    public Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Plan olayı: {ScheduleEvent}", scheduleEvent);
        return Task.CompletedTask;
    }
}
