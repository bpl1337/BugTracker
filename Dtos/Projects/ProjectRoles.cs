using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Projects;

public static class ProjectRoles
{
    public static string NameOf(ProjectMembership membership) => membership switch
    {
        Teamlead => "Teamlead",
        Developer => "Developer",
        Tester => "Tester",
        _ => throw new InvalidOperationException("Неизвестная роль участника.")
    };
}
