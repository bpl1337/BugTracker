using BugTracker.Domain.Enums;

namespace BugTracker.Dtos.Bugs;

public record RejectBugRequest(RejectionReason Reason, string? DuplicateOf, string? Comment);
