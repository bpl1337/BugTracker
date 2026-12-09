using BugTracker.Domain.Enums;

namespace BugTracker.Dtos.Bugs;

public record CreateBugRequest(
    string? Title,
    string? Description,
    List<string>? Steps,
    string? ExpectedResult,
    string? ActualResult,
    Severity Severity,
    BugPriority Priority,
    string? FoundIn);
