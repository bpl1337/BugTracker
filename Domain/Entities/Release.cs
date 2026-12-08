using System.Text.RegularExpressions;
using BugTracker.Domain.Exceptions;

namespace BugTracker.Domain.Entities;

public class Release
{
    private static readonly Regex VersionPattern = new(@"^[0-9]+\.[0-9]+(\.[0-9]+)?$");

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

        version = NormalizeVersion(version);
        if (Project.Releases.Any(r => r != this && r.Version == version))
            throw new DomainException($"Релиз {version} уже есть в проекте.");

        if (!IsReleased && dueDate is not null && dueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new DomainException("Дата релиза не может быть в прошлом.");

        Version = version;
        DueDate = dueDate;
    }

    public void MarkReleased(Teamlead by)
    {
        EnsureActiveTeamlead(by);
        IsReleased = true;
    }

    internal static string NormalizeVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
            throw new DomainException("Укажите версию релиза.");

        version = version.Trim();
        if (!VersionPattern.IsMatch(version))
            throw new DomainException("Версия должна быть в формате 1.0 или 1.0.1.");

        return version;
    }

    private void EnsureActiveTeamlead(Teamlead by)
    {
        if (!by.IsActive || by.ProjectId != ProjectId)
            throw new ForbiddenException("Это действие доступно только действующему тимлиду проекта.");
    }
}
