using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record BugListItemResponse(
    string Code,
    string Title,
    string Status,
    string Priority,
    string Severity,
    string? Assignee,
    DateOnly? Deadline,
    string? FixedIn,
    bool IsOverdue)
{
    public static BugListItemResponse From(Bug bug, DateOnly today) =>
        new(bug.GetCode(),
            bug.Title,
            bug.Status.ToString(),
            bug.Priority.ToString(),
            bug.Severity.ToString(),
            bug.Assignee is null ? null : MemberNames.Of(bug.Assignee),
            bug.Deadline,
            bug.FixedIn?.Version,
            bug.IsOverdue(today));
}
