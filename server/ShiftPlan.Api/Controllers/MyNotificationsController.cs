using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me/notifications")]
public sealed class MyNotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<NotificationDto>> Get(CancellationToken cancellationToken) =>
        notificationService.GetMineAsync(cancellationToken);

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        await notificationService.MarkAsReadAsync(id, cancellationToken);
        return NoContent();
    }
}
