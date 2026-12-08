using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record HistoryEntryResponse(DateTime ChangedAt, string Actor, string Field, string? OldValue, string? NewValue)
{
    public static HistoryEntryResponse From(HistoryEntry entry) =>
        new(entry.ChangedAt, MemberNames.Of(entry.Actor), entry.Field, entry.OldValue, entry.NewValue);
}
