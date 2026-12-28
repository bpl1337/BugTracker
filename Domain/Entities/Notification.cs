using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;

public class Notification
{
    public Guid Id { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;
    public bool IsRead { get; private set; } = false;
    public NotificationKind Kind { get; private set; }

    public Guid UserId { get; private set; }

    public Guid BugId { get; private set; }
    public Bug Bug { get; private set; } = null!;

    internal Notification(Guid userId, Bug bug, NotificationKind kind, string text)
    {
        UserId = userId;
        Bug = bug;
        BugId = bug.Id;
        Kind = kind;
        Text = text;
    }

    private Notification() { }

    public void MarkRead()
    {
        IsRead = true;
    }
}
