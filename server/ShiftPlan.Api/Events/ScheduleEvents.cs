using Microsoft.Extensions.Logging;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Events;

// Duyuru kayıttan sonra yapıldığı için gözlemci hatası kaydı geri almamalı ve diğerlerini durdurmamalıdır.
public sealed class ScheduleEvents(
    IEnumerable<IScheduleObserver> observers,
    ILogger<ScheduleEvents> logger) : IScheduleEvents
{
    public async Task PublishAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scheduleEvent);

        foreach (var observer in observers)
        {
            try
            {
                await observer.OnEventAsync(scheduleEvent, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Plan olayı işlenirken gözlemci hata verdi: {ObserverType}, {EventType}",
                    observer.GetType().Name,
                    scheduleEvent.GetType().Name);
            }
        }
    }
}
