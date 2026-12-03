namespace BugTracker.Domain.Entities;

public class Release
{
    public Guid Id { get; private set; }
    public string Version { get; private set; } = string.Empty;
    public DateOnly? DueDate { get; private set; }
    public bool IsReleased { get; private set; } = false;
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;

    internal Release(Project project, string version, DateOnly? dueDate)
    {
        Project = project;
        ProjectId = project.Id;
        Version = version;
        DueDate = dueDate;
    }

    private Release() { }

    public void Update(Teamlead by, string version, DateOnly? dueDate)
    {
        EnsureActiveTeamlead(by);

        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("Укажите версию релиза.", nameof(version));

        version = version.Trim();
        if (Project.Releases.Any(r => r != this && r.Version == version))
            throw new InvalidOperationException($"Релиз {version} уже есть в проекте.");

        if (!IsReleased && dueDate is not null && dueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new InvalidOperationException("Дата релиза не может быть в прошлом.");

        Version = version;
        DueDate = dueDate;
    }

    public void MarkReleased(Teamlead by)
    {
        EnsureActiveTeamlead(by);
        IsReleased = true;
    }

    private void EnsureActiveTeamlead(Teamlead by)
    {
        if (!by.IsActive || by.ProjectId != ProjectId)
            throw new InvalidOperationException("Это действие доступно только действующему тимлиду проекта.");
    }
}
