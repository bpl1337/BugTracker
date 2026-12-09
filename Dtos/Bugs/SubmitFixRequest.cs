namespace BugTracker.Dtos.Bugs;

public record SubmitFixRequest(string? Release, List<string>? Links, string? Comment);
