using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;
using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;
public class Project
{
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

    public Project(User creator, string name, string key, string? repositoryUrl = null, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(creator);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Укажите название проекта.", nameof(name));

        Name = name.Trim();
        Key = NormalizeKey(key);
        RepositoryUrl = string.IsNullOrWhiteSpace(repositoryUrl) ? null : repositoryUrl.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        var teamlead = new Teamlead();
        teamlead.Join(creator, this);
        Memberships.Add(teamlead);
    }

    private Project() { }

    public static string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Укажите ключ проекта.", nameof(key));

        return key.Trim().ToUpperInvariant();
    }
    
    public Release AddRelease(Teamlead by, string version, DateOnly? dueDate)
    {
        EnsureActiveTeamlead(by);

        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("Укажите версию релиза.", nameof(version));

        version = version.Trim();
        if (Releases.Any(r => r.Version == version))
            throw new InvalidOperationException($"Релиз {version} уже есть в проекте.");
        
        if (dueDate is not null && dueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new InvalidOperationException("Дата релиза не может быть в прошлом.");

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
            ?? throw new InvalidOperationException("Пользователь не является участником проекта.");

        if (current is Teamlead)
            throw new InvalidOperationException("Роль тимлида изменить нельзя.");

        if (typeof(T) == typeof(Teamlead))
            throw new InvalidOperationException("Назначить тимлида через смену роли нельзя.");

        if (current is T)
            throw new InvalidOperationException("У участника уже эта роль.");

        current.Deactivate(by);
        return AddMember<T>(by, user);
    }

    public ProjectMembership? FindMembership(User user)
    {
        return Memberships.FirstOrDefault(m => m.IsActive && BelongsTo(m, user));
    }

    public Bug CreateBug(Tester author, string title, string description,
        string stepsToReproduce, string expectedResult, string actualResult,
        Severity severity, BugPriority priority, Release? foundIn)
    {
        if (!author.IsActive || author.ProjectId != Id)
            throw new InvalidOperationException("Баги могут заводить только тестировщики этого проекта.");
        
        Require(title, "Заголовок");
        Require(description, "Описание");
        Require(stepsToReproduce, "Шаги воспроизведения");
        Require(expectedResult, "Ожидаемый результат");
        Require(actualResult, "Фактический результат");

        if (foundIn is not null && foundIn.ProjectId != Id)
            throw new InvalidOperationException("Релиз принадлежит другому проекту.");

        var bug = new Bug(this, author, NextBugNumber, title.Trim(), description.Trim(),
            stepsToReproduce.Trim(), expectedResult.Trim(), actualResult.Trim(),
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
            throw new InvalidOperationException("Нет доступа к проекту.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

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
            throw new InvalidOperationException("Это действие доступно только действующему тимлиду проекта.");
    }
    
    private T AddMember<T>(Teamlead by, User user) where T : ProjectMembership, new()
    {
        EnsureActiveTeamlead(by);
        
        if (FindMembership(user) is not null)
            throw new InvalidOperationException("Этот пользователь уже участник проекта.");
        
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

    private static void Require(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"Заполните обязательное поле «{fieldName}».");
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
