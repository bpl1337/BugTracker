using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Notifications;

public record NotificationResponse(
    Guid Id,
    string Text,
    string Kind,
    DateTime CreatedAt,
    bool IsRead,
    string ProjectKey,
    string BugCode)
{
    public static NotificationResponse From(Notification notification) =>
        new(notification.Id,
            notification.Text,
            notification.Kind.ToString(),
            notification.CreatedAt,
            notification.IsRead,
            notification.Bug.Project.Key,
            notification.Bug.GetCode());
}
