using BugTracker.Domain.Enums;

namespace BugTracker.Dtos.Bugs;

public record PlanBugRequest(
    BugPriority Priority,
    PriorityBasis Basis,
    string? Note,
    string? Release,
    DateOnly Deadline,
    Guid? AssigneeUserId);
