using BugTracker.Domain.Entities;
using BugTracker.Dtos.Projects;

namespace BugTracker.Dtos.Members;

public record MemberResponse(Guid UserId, string Name, string Surname, string Email, string Role)
{
    public static MemberResponse From(ProjectMembership membership) =>
        new(membership.UserId, membership.User.Name, membership.User.Surname, membership.User.Email, ProjectRoles.NameOf(membership));
}
