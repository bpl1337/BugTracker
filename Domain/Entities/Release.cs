using System.Text.RegularExpressions;
using BugTracker.Domain.Exceptions;
using BugTracker.Domain.Validation;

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

    // Создаёт релиз проекта с версией и плановой датой; вызывается из Project.AddRelease после проверок.
    internal Release(Project project, string version, DateOnly? dueDate)
    {
        Project = project;
        ProjectId = project.Id;
        Version = version;
        DueDate = dueDate;
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private Release() { }

    // Меняет версию и дату релиза; только тимлид, версия уникальна в проекте, у невыпущенного релиза дата не в прошлом.
    public void Update(Teamlead by, string? version, DateOnly? dueDate)
    {
        EnsureActiveTeamlead(by);

        version = NormalizeVersion(version);
        if (Project.Releases.Any(r => r != this && r.Version == version))
            throw new DomainException($"Релиз {version} уже есть в проекте.");

        if (!IsReleased && dueDate is not null && dueDate < AppClock.Today)
            throw new DomainException("Дата релиза не может быть в прошлом.");

        Version = version;
        DueDate = dueDate;
    }

    // Отмечает релиз выпущенным; только тимлид проекта, повторный выпуск запрещён.
    public void MarkReleased(Teamlead by)
    {
        EnsureActiveTeamlead(by);
        if (IsReleased)
            throw new DomainException($"Релиз {Version} уже выпущен.");

        IsReleased = true;
    }

    // Проверяет и обрезает версию релиза: обязательна и в формате 1.0 или 1.0.1; используется при создании и изменении релиза.
    internal static string NormalizeVersion(string? version)
    {
        var trimmed = TextRules.Required(version, 50, "Укажите версию релиза.", "Версия релиза");
        if (!VersionPattern.IsMatch(trimmed))
            throw new DomainException("Версия должна быть в формате 1.0 или 1.0.1.");

        return trimmed;
    }

    // Проверяет, что действие выполняет действующий тимлид этого проекта, иначе бросает ForbiddenException (403).
    private void EnsureActiveTeamlead(Teamlead by)
    {
        if (!by.IsActive || by.ProjectId != ProjectId)
            throw new ForbiddenException("Это действие доступно только действующему тимлиду проекта.");
    }
}
