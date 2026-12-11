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

    // Создаёт уведомление пользователю о событии по багу; вызывается из Bug при создании, смене статуса и назначении ответственного.
    internal Notification(Guid userId, Bug bug, NotificationKind kind, string text)
    {
        UserId = userId;
        Bug = bug;
        BugId = bug.Id;
        Kind = kind;
        Text = text;
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private Notification() { }

    // Помечает уведомление прочитанным, чтобы оно пропало из списка непрочитанных.
    public void MarkRead()
    {
        IsRead = true;
    }
}
