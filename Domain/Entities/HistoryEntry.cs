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

    internal HistoryEntry(Guid bugId, ProjectMembership actor, string field, string? oldValue, string? newValue)
    {
        BugId = bugId;
        Actor = actor;
        ActorId = actor.Id;
        Field = field;
        OldValue = oldValue;
        NewValue = newValue;
    }

    private HistoryEntry() { }
}
