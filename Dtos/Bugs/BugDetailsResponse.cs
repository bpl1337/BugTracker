using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record BugDetailsResponse(
    string Code,
    string Title,
    string Description,
    List<string> Steps,
    string ExpectedResult,
    string ActualResult,
    string Status,
    string Severity,
    string Priority,
    string? PriorityBasis,
    string? PriorityNote,
    DateOnly? Deadline,
    bool IsOverdue,
    DateTime CreatedAt,
    string Author,
    string? Assignee,
    string? FoundIn,
    string? PlannedIn,
    string? FixedIn,
    string? RejectionReason,
    string? RejectionComment,
    string? DuplicateOf,
    int ReturnCount,
    List<HistoryEntryResponse> History,
    List<CommentResponse> Comments,
    List<AttachmentResponse> Attachments,
    List<CodeChangeResponse> CodeChanges,
    List<VerificationResponse> Verifications,
    List<string> AllowedActions)
{
    public static BugDetailsResponse From(Bug bug, ProjectMembership viewer, DateOnly today) =>
        new(bug.GetCode(),
            bug.Title,
            bug.Description,
            SplitSteps(bug.StepsToReproduce),
            bug.ExpectedResult,
            bug.ActualResult,
            bug.Status.ToString(),
            bug.Severity.ToString(),
            bug.Priority.ToString(),
            bug.PriorityBasis?.ToString(),
            bug.PriorityNote,
            bug.Deadline,
            bug.IsOverdue(today),
            bug.CreatedAt,
            MemberNames.Of(bug.Author),
            bug.Assignee is null ? null : MemberNames.Of(bug.Assignee),
            bug.FoundIn?.Version,
            bug.PlannedIn?.Version,
            bug.FixedIn?.Version,
            bug.RejectionReason?.ToString(),
            bug.RejectionComment,
            bug.DuplicateOf?.GetCode(),
            bug.GetReturnCount(),
            bug.History.OrderBy(h => h.ChangedAt).Select(HistoryEntryResponse.From).ToList(),
            bug.Comments.OrderBy(c => c.CreatedAt).Select(CommentResponse.From).ToList(),
            bug.Attachments.Select(AttachmentResponse.From).ToList(),
            bug.CodeChanges.Select(CodeChangeResponse.From).ToList(),
            bug.Verifications.OrderBy(v => v.VerifiedAt).Select(VerificationResponse.From).ToList(),
            viewer.GetAllowedActions(bug).Select(a => a.ToString()).ToList());

    private static List<string> SplitSteps(string steps) =>
        steps.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
