using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetMineAsync(CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default);
}
