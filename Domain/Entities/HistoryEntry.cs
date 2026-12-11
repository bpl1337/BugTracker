namespace BugTracker.Domain.Entities;

public class HistoryEntry
{
    public Guid Id { get; private set; }

    public DateTime ChangedAt { get; private init; } = DateTime.UtcNow;
    public string Field { get; private set; } = string.Empty;
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }

    public Guid BugId { get; private set; }

    public Guid ActorId { get; private set; }
    public ProjectMembership Actor { get; private set; } = null!;

    // Создаёт запись истории изменения поля бага (кто, что и с какого значения на какое поменял); вызывается из Bug при изменениях.
    internal HistoryEntry(Guid bugId, ProjectMembership actor, string field, string? oldValue, string? newValue)
    {
        BugId = bugId;
        Actor = actor;
        ActorId = actor.Id;
        Field = field;
        OldValue = oldValue;
        NewValue = newValue;
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private HistoryEntry() { }
}
