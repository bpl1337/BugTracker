namespace BugTracker.Dtos.Projects;

public record CreateProjectRequest(string? Name, string? Key, string? RepositoryUrl, string? Description);
