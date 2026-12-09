using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;
using BugTracker.Domain.Enums;
using BugTracker.Domain.Exceptions;
using BugTracker.Domain.Validation;

namespace BugTracker.Domain.Entities;
public class Project
{
    private static readonly Regex KeyPattern = new(@"^[A-Za-z][A-Za-z0-9]{0,9}$");

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Key { get; private init; } = string.Empty;        
    public string? RepositoryUrl { get; private set; }              
    public string? Description { get; private set; }                
    public int NextBugNumber { get; private set; } = 1;
    
    public List<Release> Releases { get; private set; } = new();
    public List<Bug> Bugs { get; private set; } = new();
    public List<ProjectMembership> Memberships { get; private set; } = new();
    [NotMapped]
    public Teamlead? Teamlead => Memberships.OfType<Teamlead>().FirstOrDefault();

    public Project(User creator, string? name, string? key, string? repositoryUrl = null, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(creator);

        Name = TextRules.Required(name, 200, "Укажите название проекта.", "Название проекта");
        Key = ValidateKey(key);
        RepositoryUrl = NormalizeRepositoryUrl(repositoryUrl);
        Description = TextRules.Optional(description, 2000, "Описание проекта");

        var teamlead = new Teamlead();
        teamlead.Join(creator, this);
        Memberships.Add(teamlead);
    }

    private Project() { }

    public static string NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new DomainException("Укажите ключ проекта.");

        return key.Trim().ToUpperInvariant();
    }

    private static string ValidateKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new DomainException("Укажите ключ проекта.");

        var trimmed = key.Trim();
        if (!KeyPattern.IsMatch(trimmed))
            throw new DomainException("Ключ проекта: от 1 до 10 латинских букв и цифр, начинается с буквы.");

        return trimmed.ToUpperInvariant();
    }

    private static string? NormalizeRepositoryUrl(string? repositoryUrl)
    {
        var trimmed = TextRules.Optional(repositoryUrl, 500, "Адрес репозитория");
        if (trimmed is null)
            return null;

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new DomainException("Адрес репозитория должен начинаться с http:// или https://.");

        return trimmed;
    }
    
    public Release AddRelease(Teamlead by, string? version, DateOnly? dueDate)
    {
        EnsureActiveTeamlead(by);

        version = Release.NormalizeVersion(version);
        if (Releases.Any(r => r.Version == version))
            throw new DomainException($"Релиз {version} уже есть в проекте.");
        
        if (dueDate is not null && dueDate < AppClock.Today)
            throw new DomainException("Дата релиза не может быть в прошлом.");

        var release = new Release(this, version, dueDate);
        Releases.Add(release);
        return release;
    }
    
    public Developer AddDeveloper(Teamlead by, User user) => AddMember<Developer>(by, user);
    public Tester AddTester(Teamlead by, User user) => AddMember<Tester>(by, user);
    
    public T ChangeRole<T>(Teamlead by, User user) where T : ProjectMembership, new()
    {
        EnsureActiveTeamlead(by);

        var current = FindMembership(user)
            ?? throw new NotFoundException("Пользователь не является участником проекта.");

        if (current is Teamlead)
            throw new DomainException("Роль тимлида изменить нельзя.");

        if (typeof(T) == typeof(Teamlead))
            throw new DomainException("Назначить тимлида через смену роли нельзя.");

        if (current is T)
            throw new DomainException("У участника уже эта роль.");

        current.Deactivate(by);
        return AddMember<T>(by, user);
    }

    public ProjectMembership? FindMembership(User user)
    {
        return Memberships.FirstOrDefault(m => m.IsActive && BelongsTo(m, user));
    }

    public Bug CreateBug(Tester author, string? title, string? description,
        string? stepsToReproduce, string? expectedResult, string? actualResult,
        Severity severity, BugPriority priority, Release? foundIn)
    {
        if (!author.IsActive || author.ProjectId != Id)
            throw new ForbiddenException("Баги могут заводить только тестировщики этого проекта.");
        
        var titleText = TextRules.Limit(Require(title, "Заголовок"), 300, "Заголовок");
        var descriptionText = Require(description, "Описание");
        var stepsText = Require(stepsToReproduce, "Шаги воспроизведения");
        var expectedText = Require(expectedResult, "Ожидаемый результат");
        var actualText = Require(actualResult, "Фактический результат");

        if (foundIn is not null && foundIn.ProjectId != Id)
            throw new DomainException("Релиз принадлежит другому проекту.");

        var bug = new Bug(this, author, NextBugNumber, titleText, descriptionText,
            stepsText, expectedText, actualText,
            severity, priority, foundIn);
        NextBugNumber++;
        Bugs.Add(bug);

        return bug;
    }
    
    public List<Bug> FindSimilar(string title)
    {
        var wanted = Stems(title);
        if (wanted.Count == 0)
            return new List<Bug>();

        return Bugs
            .Where(b => Stems(b.Title).Overlaps(wanted))
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
    }
    
    public List<Bug> GetBugs(ProjectMembership viewer, BugFilter filter, string? query)
    {
        if (!viewer.IsActive || viewer.ProjectId != Id)
            throw new ForbiddenException("Нет доступа к проекту.");

        var today = AppClock.Today;

        IEnumerable<Bug> bugs = filter switch
        {
            BugFilter.Mine => Bugs.Where(b => b.AssigneeId == viewer.Id || b.AuthorId == viewer.Id),
            BugFilter.Free => Bugs.Where(b => b.Status == BugStatus.Planned && b.AssigneeId is null),
            BugFilter.NeedsTriage => Bugs.Where(b => b.Status == BugStatus.New),
            BugFilter.AwaitingReview => Bugs.Where(b => b.Status == BugStatus.InReview),
            BugFilter.Overdue => Bugs.Where(b => b.IsOverdue(today)),
            _ => Bugs  
        };

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim();
            bugs = bugs.Where(b =>
                b.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                $"{Key}{b.Number}".Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        return bugs
            .OrderBy(b => b.Priority)
            .ThenBy(b => b.Deadline ?? DateOnly.MaxValue)  
            .ThenBy(b => b.Number)
            .ToList();
    }
    
    private void EnsureActiveTeamlead(Teamlead by)
    {
        if (!by.IsActive || by.ProjectId != Id)
            throw new ForbiddenException("Это действие доступно только действующему тимлиду проекта.");
    }
    
    private T AddMember<T>(Teamlead by, User user) where T : ProjectMembership, new()
    {
        EnsureActiveTeamlead(by);
        
        if (FindMembership(user) is not null)
            throw new DomainException("Этот пользователь уже участник проекта.");
        
        var former = Memberships.OfType<T>().FirstOrDefault(m => BelongsTo(m, user));
        if (former is not null)
        {
            former.Activate();
            return former;
        }
        
        var member = new T();
        member.Join(user, this);
        Memberships.Add(member);
        return member;
    }
    
    private static bool BelongsTo(ProjectMembership membership, User user)
    {
        return (user.Id != Guid.Empty && membership.UserId == user.Id)
               || ReferenceEquals(membership.User, user);
    }

    private static string Require(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"Заполните обязательное поле «{fieldName}».");

        return value.Trim();
    }
    
    private static HashSet<string> Stems(string text)
    {
        return Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+")
            .Select(m => m.Value)
            .Where(w => w.Length >= 4)
            .Select(w => w[..Math.Min(5, w.Length)])
            .ToHashSet();
    }
}
