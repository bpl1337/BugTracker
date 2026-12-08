using BugTracker.Auth;
using BugTracker.Dtos.Notifications;
using BugTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly BugTrackerService _service;

    public NotificationsController(BugTrackerService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<NotificationResponse>>> GetAll([FromQuery] bool unreadOnly = false)
    {
        var notifications = await _service.GetNotificationsAsync(User.GetUserId(), unreadOnly);
        return Ok(notifications.Select(NotificationResponse.From).ToList());
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountResponse>> GetUnreadCount()
    {
        var count = await _service.CountUnreadNotificationsAsync(User.GetUserId());
        return Ok(new UnreadCountResponse(count));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        await _service.MarkNotificationReadAsync(User.GetUserId(), id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await _service.MarkAllNotificationsReadAsync(User.GetUserId());
        return NoContent();
    }
}
