using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public static class MemberNames
{
    public static string Of(ProjectMembership membership) =>
        $"{membership.User.Name} {membership.User.Surname}".Trim();
}
