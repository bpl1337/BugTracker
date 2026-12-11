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

    // Получает сервис через DI, чтобы методы контроллера могли работать с данными.
    public NotificationsController(BugTrackerService service)
    {
        _service = service;
    }

    // GET /api/notifications: отдаёт уведомления текущего пользователя, можно только непрочитанные; нужен для списка уведомлений.
    [HttpGet]
    public async Task<ActionResult<List<NotificationResponse>>> GetAll([FromQuery] bool unreadOnly = false)
    {
        var notifications = await _service.GetNotificationsAsync(User.GetUserId(), unreadOnly);
        return Ok(notifications.Select(NotificationResponse.From).ToList());
    }

    // GET /api/notifications/unread-count: отдаёт число непрочитанных уведомлений; нужен для значка-счётчика в шапке.
    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountResponse>> GetUnreadCount()
    {
        var count = await _service.CountUnreadNotificationsAsync(User.GetUserId());
        return Ok(new UnreadCountResponse(count));
    }

    // POST /api/notifications/{id}/read: помечает одно уведомление прочитанным; нужен при клике на уведомление.
    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        await _service.MarkNotificationReadAsync(User.GetUserId(), id);
        return NoContent();
    }

    // POST /api/notifications/read-all: помечает все уведомления прочитанными; нужен для кнопки «Прочитать все».
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await _service.MarkAllNotificationsReadAsync(User.GetUserId());
        return NoContent();
    }
}
