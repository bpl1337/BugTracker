using BugTracker.Domain.Entities;

namespace BugTracker.Dtos.Releases;

public record ReleaseResponse(Guid Id, string Version, DateOnly? DueDate, bool IsReleased)
{
    public static ReleaseResponse From(Release release) =>
        new(release.Id, release.Version, release.DueDate, release.IsReleased);
}
