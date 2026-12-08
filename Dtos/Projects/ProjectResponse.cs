using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Projects;

public record ProjectResponse(string Key, string Name, string? RepositoryUrl, string? Description, string Role)
{
    public static ProjectResponse From(Project project) =>
        new(project.Key, project.Name, project.RepositoryUrl, project.Description, ProjectRoles.NameOf(project.Memberships.Single()));
}
