using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Services;

public sealed class NotificationService(
    INotificationRepository notificationRepository,
    ICurrentUser currentUser) : INotificationService
{
    public async Task<IReadOnlyList<NotificationDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var notifications = await notificationRepository.GetForUserAsync(currentUser.UserId, cancellationToken);

        return notifications
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Kind,
                notification.Message,
                DateTime.SpecifyKind(notification.CreatedAt, DateTimeKind.Utc),
                notification.IsRead))
            .ToList();
    }

    public async Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default)
    {
        var notification = await notificationRepository.FindForUserAsync(id, currentUser.UserId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Bildirim bulunamadı.");
        notification.IsRead = true;
        await notificationRepository.SaveChangesAsync(cancellationToken);
    }
}
