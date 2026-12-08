using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Bugs;

public record CodeChangeResponse(string Url, string Kind)
{
    public static CodeChangeResponse From(CodeChange change) =>
        new(change.Url, change.Kind.ToString());
}
