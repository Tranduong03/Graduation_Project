using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/notifications")]
[Authorize]
public class NotificationsController : BaseApiController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyNotifications()
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        var notifications = await _notificationService.GetUserNotificationsAsync(userId.Value);
        return OkResponse(notifications);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        var count = await _notificationService.GetUnreadCountAsync(userId.Value);
        return OkResponse(count);
    }

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        await _notificationService.MarkAsReadAsync(id, userId.Value);
        return OkMessage();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        await _notificationService.MarkAllAsReadAsync(userId.Value);
        return OkMessage();
    }
}
