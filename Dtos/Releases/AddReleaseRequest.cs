namespace BugTracker.Dtos.Releases;

public record AddReleaseRequest(string? Version, DateOnly? DueDate);
