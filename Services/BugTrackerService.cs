using BugTracker.Data;
using BugTracker.Domain;
using BugTracker.Domain.Entities;
using BugTracker.Domain.Enums;
using BugTracker.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BugTracker.Services;

public class BugTrackerService
{
    private const string EmailTakenMessage = "Пользователь с такой почтой уже зарегистрирован.";
    private const string InvalidCredentialsMessage = "Неверная почта или пароль.";
    private const string KeyTakenMessage = "Ключ уже занят.";
    private const string MemberExistsMessage = "Этот пользователь уже участник проекта.";
    private const string UnknownRoleMessage = "Неизвестная роль участника.";
    private const string BugNotFoundMessage = "Баг не найден.";
    private const int CreateBugAttempts = 3;
    private const int NotificationsLimit = 100;

    private readonly AppDbContext _db;
    private readonly AttachmentStorage _storage;

    public BugTrackerService(AppDbContext db, AttachmentStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<User> RegisterUserAsync(string? name, string? surname, string? email, string? password)
    {
        var user = new User(email, name, surname, password);
        var normalizedEmail = user.Email;

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail))
            throw new DomainException(EmailTakenMessage);

        _db.Users.Add(user);

        await SaveUniqueAsync(EmailTakenMessage);
        return user;
    }

    public async Task<User> AuthenticateAsync(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new DomainException(InvalidCredentialsMessage);

        var normalizedEmail = email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user is null || !user.CheckPassword(password))
            throw new DomainException(InvalidCredentialsMessage);

        return user;
    }

    public Task<User?> FindUserAsync(Guid userId)
    {
        return _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
    }

    public Task<bool> IsKeyTakenAsync(string? key)
    {
        var normalizedKey = Project.NormalizeKey(key);
        return _db.Projects.AnyAsync(p => p.Key == normalizedKey);
    }

    public Task<List<Project>> GetProjectsAsync(Guid userId)
    {
        return _db.Projects
            .AsNoTracking()
            .Where(p => p.Memberships.Any(m => m.UserId == userId && m.IsActive))
            .Include(p => p.Memberships.Where(m => m.UserId == userId && m.IsActive))
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Project> GetProjectAsync(Guid userId, string key)
    {
        var normalizedKey = Project.NormalizeKey(key);

        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Memberships.Where(m => m.UserId == userId && m.IsActive))
            .FirstOrDefaultAsync(p => p.Key == normalizedKey)
            ?? throw new NotFoundException("Проект не найден.");

        if (project.Memberships.Count == 0)
            throw new ForbiddenException("Нет доступа к проекту.");

        return project;
    }

    public async Task<Project> CreateProjectAsync(
        Guid creatorId, string? name, string? key, string? repositoryUrl, string? description)
    {
        var creator = await _db.Users.FirstOrDefaultAsync(u => u.Id == creatorId)
            ?? throw new NotFoundException("Пользователь не найден.");

        if (await IsKeyTakenAsync(key))
            throw new DomainException(KeyTakenMessage);

        var project = new Project(creator, name, key, repositoryUrl, description);
        _db.Projects.Add(project);

        await SaveUniqueAsync(KeyTakenMessage);
        return project;
    }

    public async Task<List<ProjectMembership>> GetMembersAsync(Guid userId, string key)
    {
        var normalizedKey = Project.NormalizeKey(key);

        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Memberships.Where(m => m.IsActive))
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Key == normalizedKey)
            ?? throw new NotFoundException("Проект не найден.");

        if (!project.Memberships.Any(m => m.UserId == userId))
            throw new ForbiddenException("Нет доступа к проекту.");

        return project.Memberships
            .OrderBy(m => m is Teamlead ? 0 : 1)
            .ThenBy(m => m.User.Name)
            .ThenBy(m => m.User.Surname)
            .ToList();
    }

    public async Task<ProjectMembership> AddMemberAsync(Guid userId, string key, string? email, string? role)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key);
        var normalizedEmail = User.NormalizeEmail(email);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail)
            ?? throw new NotFoundException("Пользователь с такой почтой не найден.");

        ProjectMembership membership = role switch
        {
            "Developer" => project.AddDeveloper(teamlead, user),
            "Tester" => project.AddTester(teamlead, user),
            _ => throw new DomainException(UnknownRoleMessage)
        };

        await SaveUniqueAsync(MemberExistsMessage);
        return membership;
    }

    public async Task ChangeMemberRoleAsync(Guid userId, string key, Guid memberUserId, string? role)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == memberUserId)
            ?? throw new NotFoundException("Пользователь не найден.");

        switch (role)
        {
            case "Developer":
                project.ChangeRole<Developer>(teamlead, user);
                break;
            case "Tester":
                project.ChangeRole<Tester>(teamlead, user);
                break;
            default:
                throw new DomainException(UnknownRoleMessage);
        }

        await SaveDeactivationsFirstAsync();
    }

    public async Task RemoveMemberAsync(Guid userId, string key, Guid memberUserId)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key);

        var membership = project.Memberships.FirstOrDefault(m => m.UserId == memberUserId && m.IsActive)
            ?? throw new NotFoundException("Пользователь не является участником проекта.");

        membership.Deactivate(teamlead);
        await _db.SaveChangesAsync();
    }

    public async Task<List<Release>> GetReleasesAsync(Guid userId, string key)
    {
        var normalizedKey = Project.NormalizeKey(key);

        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Memberships.Where(m => m.UserId == userId && m.IsActive))
            .Include(p => p.Releases)
            .FirstOrDefaultAsync(p => p.Key == normalizedKey)
            ?? throw new NotFoundException("Проект не найден.");

        if (project.Memberships.Count == 0)
            throw new ForbiddenException("Нет доступа к проекту.");

        return project.Releases
            .OrderBy(r => r.DueDate ?? DateOnly.MaxValue)
            .ThenBy(r => System.Version.Parse(r.Version))
            .ToList();
    }

    public async Task<Release> AddReleaseAsync(Guid userId, string key, string? version, DateOnly? dueDate)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key, withReleases: true);

        var release = project.AddRelease(teamlead, version, dueDate);

        await SaveUniqueAsync($"Релиз {release.Version} уже есть в проекте.");
        return release;
    }

    public async Task MarkReleasedAsync(Guid userId, string key, string version)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key, withReleases: true);

        var trimmed = version.Trim();
        var release = project.Releases.FirstOrDefault(r => r.Version == trimmed)
            ?? throw new NotFoundException("Релиз не найден.");

        release.MarkReleased(teamlead);
        await _db.SaveChangesAsync();
    }

    public DateOnly GetToday() => AppClock.Today;

    public async Task<List<Bug>> GetBugsAsync(Guid userId, string key, BugFilter filter, string? query)
    {
        var (project, viewer) = await LoadProjectWithBugsAsync(userId, key);
        return project.GetBugs(viewer, filter, query);
    }

    public async Task<List<Bug>> FindSimilarBugsAsync(Guid userId, string key, string title)
    {
        var (project, _) = await LoadProjectWithBugsAsync(userId, key);
        return project.FindSimilar(title);
    }

    public async Task<(Bug Bug, ProjectMembership Viewer)> GetBugAsync(Guid userId, string key, string code)
    {
        var project = await GetProjectAsync(userId, key);
        var viewer = project.Memberships.Single();
        var number = ParseBugNumber(code, project.Key);

        var bug = await _db.Bugs
            .AsNoTracking()
            .Include(b => b.Project)
            .Include(b => b.Author).ThenInclude(a => a.User)
            .Include(b => b.Assignee).ThenInclude(a => a!.User)
            .Include(b => b.FoundIn)
            .Include(b => b.PlannedIn)
            .Include(b => b.FixedIn)
            .Include(b => b.DuplicateOf).ThenInclude(d => d!.Project)
            .Include(b => b.History).ThenInclude(h => h.Actor).ThenInclude(a => a.User)
            .Include(b => b.Comments).ThenInclude(c => c.Author).ThenInclude(a => a.User)
            .Include(b => b.Attachments)
            .Include(b => b.CodeChanges)
            .Include(b => b.Verifications).ThenInclude(v => v.Tester).ThenInclude(t => t.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.ProjectId == project.Id && b.Number == number)
            ?? throw new NotFoundException(BugNotFoundMessage);

        return (bug, viewer);
    }

    public async Task<Bug> CreateBugAsync(Guid userId, string key, string? title, string? description,
        List<string>? steps, string? expectedResult, string? actualResult,
        Severity severity, BugPriority priority, string? foundInVersion)
    {
        var normalizedKey = Project.NormalizeKey(key);
        var stepsText = string.Join("\n", (steps ?? new List<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()));

        for (var attempt = 1; ; attempt++)
        {
            var project = await _db.Projects
                .Include(p => p.Memberships.Where(m => m.IsActive))
                .ThenInclude(m => m.User)
                .Include(p => p.Releases)
                .FirstOrDefaultAsync(p => p.Key == normalizedKey)
                ?? throw new NotFoundException("Проект не найден.");

            var membership = project.Memberships.FirstOrDefault(m => m.UserId == userId)
                ?? throw new ForbiddenException("Нет доступа к проекту.");

            if (membership is not Tester tester)
                throw new ForbiddenException("Баги могут заводить только тестировщики этого проекта.");

            var foundIn = FindRelease(project, foundInVersion);

            var bug = project.CreateBug(tester, title, description, stepsText,
                expectedResult, actualResult, severity, priority, foundIn);

            try
            {
                await _db.SaveChangesAsync();
                return bug;
            }
            catch (DbUpdateConcurrencyException) when (attempt < CreateBugAttempts)
            {
                _db.ChangeTracker.Clear();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new DomainException("Не удалось создать баг, попробуйте ещё раз.");
            }
        }
    }

    public async Task<Comment> AddCommentAsync(Guid userId, string key, string code, string? text)
    {
        var (_, bug, author) = await LoadBugForChangeAsync(userId, key, code);

        var comment = bug.AddComment(author, text);
        await _db.SaveChangesAsync();
        return comment;
    }

    public async Task<Attachment> AddAttachmentAsync(Guid userId, string key, string code,
        AttachmentKind kind, string fileName, long sizeBytes, Stream content)
    {
        var (_, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Tester tester)
            throw new ForbiddenException("Прикреплять файлы может только автор бага.");

        var storageName = Guid.NewGuid().ToString("N");
        var attachment = bug.AddAttachment(tester, kind, Path.GetFileName(fileName), sizeBytes, storageName);

        await _storage.SaveAsync(storageName, content);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            _storage.Delete(storageName);
            throw;
        }

        return attachment;
    }

    public async Task<(Attachment Attachment, Stream Content)> OpenAttachmentAsync(
        Guid userId, string key, string code, Guid attachmentId)
    {
        var project = await GetProjectAsync(userId, key);
        var number = ParseBugNumber(code, project.Key);

        var attachment = await _db.Attachments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attachmentId
                && _db.Bugs.Any(b => b.Id == a.BugId && b.ProjectId == project.Id && b.Number == number))
            ?? throw new NotFoundException("Вложение не найдено.");

        return (attachment, _storage.Open(attachment.StoragePath));
    }

    public async Task PlanBugAsync(Guid userId, string key, string code, BugPriority priority,
        PriorityBasis basis, string? note, string? release, DateOnly deadline, Guid? assigneeUserId)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Teamlead teamlead)
            throw new ForbiddenException("Планировать баг может только тимлид проекта.");

        var assignee = assigneeUserId is null ? null : FindDeveloper(project, assigneeUserId.Value);

        bug.Plan(teamlead, priority, basis, note, RequireRelease(project, release), deadline, assignee);
        await _db.SaveChangesAsync();
    }

    public async Task RejectBugAsync(Guid userId, string key, string code, RejectionReason reason,
        string? duplicateOfCode, string? comment)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Teamlead teamlead)
            throw new ForbiddenException("Отклонить баг может только тимлид проекта.");

        Bug? original = null;
        if (!string.IsNullOrWhiteSpace(duplicateOfCode))
        {
            var originalNumber = ParseBugNumber(duplicateOfCode, project.Key);
            original = await LoadTrackedBugAsync(project, originalNumber)
                ?? throw new NotFoundException("Исходный баг не найден.");
        }

        bug.Reject(teamlead, reason, original, comment);
        await _db.SaveChangesAsync();
    }

    public async Task AssignBugAsync(Guid userId, string key, string code, Guid developerUserId)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Teamlead teamlead)
            throw new ForbiddenException("Назначать ответственного может только тимлид проекта.");

        bug.AssignResponsible(teamlead, FindDeveloper(project, developerUserId));
        await _db.SaveChangesAsync();
    }

    public async Task TakeBugAsync(Guid userId, string key, string code)
    {
        var (_, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Developer developer)
            throw new ForbiddenException("Взять баг в работу может только разработчик проекта.");

        bug.TakeInWork(developer);
        await _db.SaveChangesAsync();
    }

    public async Task SubmitFixAsync(Guid userId, string key, string code,
        string? release, List<string>? links, string? comment)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Developer developer)
            throw new ForbiddenException("Передать исправление может только разработчик проекта.");

        var changes = (links ?? new List<string>())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => CodeChange.FromInput(l, project.RepositoryUrl))
            .ToList();

        var urls = changes.Select(c => c.Url).ToList();
        var existing = await _db.CodeChanges.Where(c => urls.Contains(c.Url)).ToListAsync();

        for (var i = 0; i < changes.Count; i++)
        {
            var reused = existing.FirstOrDefault(c => c.Url == changes[i].Url);
            if (reused is not null)
                changes[i] = reused;
        }

        bug.SubmitForReview(developer, RequireRelease(project, release), changes, comment);
        await _db.SaveChangesAsync();
    }

    public async Task VerifyFixAsync(Guid userId, string key, string code,
        VerificationResult result, string? release, string? reason)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Tester tester)
            throw new ForbiddenException("Проверять исправление может только тестировщик проекта.");

        bug.Verify(tester, result, FindRelease(project, release), reason);
        await _db.SaveChangesAsync();
    }

    public async Task<List<Notification>> GetNotificationsAsync(Guid userId, bool unreadOnly)
    {
        var visible = VisibleNotifications(userId);

        var unread = await visible
            .Where(n => !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        if (unreadOnly || unread.Count >= NotificationsLimit)
            return unread;

        var read = await visible
            .Where(n => n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .Take(NotificationsLimit - unread.Count)
            .ToListAsync();

        return unread.Concat(read).OrderByDescending(n => n.CreatedAt).ToList();
    }

    public Task<int> CountUnreadNotificationsAsync(Guid userId)
    {
        return VisibleNotifications(userId).CountAsync(n => !n.IsRead);
    }

    public async Task MarkNotificationReadAsync(Guid userId, Guid notificationId)
    {
        var notification = await VisibleNotifications(userId, tracking: true)
            .FirstOrDefaultAsync(n => n.Id == notificationId)
            ?? throw new NotFoundException("Уведомление не найдено.");

        notification.MarkRead();
        await _db.SaveChangesAsync();
    }

    public async Task MarkAllNotificationsReadAsync(Guid userId)
    {
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var notification in unread)
            notification.MarkRead();

        await _db.SaveChangesAsync();
    }

    private IQueryable<Notification> VisibleNotifications(Guid userId, bool tracking = false)
    {
        IQueryable<Notification> query = _db.Notifications;
        if (!tracking)
            query = query.AsNoTracking();

        return query
            .Include(n => n.Bug)
            .ThenInclude(b => b.Project)
            .Where(n => n.UserId == userId
                && n.Bug.Project.Memberships.Any(m => m.UserId == userId && m.IsActive));
    }

    private async Task<(Project Project, Bug Bug, ProjectMembership Membership)> LoadBugForChangeAsync(
        Guid userId, string key, string code)
    {
        var normalizedKey = Project.NormalizeKey(key);

        var project = await _db.Projects
            .Include(p => p.Memberships.Where(m => m.IsActive))
            .ThenInclude(m => m.User)
            .Include(p => p.Releases)
            .FirstOrDefaultAsync(p => p.Key == normalizedKey)
            ?? throw new NotFoundException("Проект не найден.");

        var membership = project.Memberships.FirstOrDefault(m => m.UserId == userId)
            ?? throw new ForbiddenException("Нет доступа к проекту.");

        var number = ParseBugNumber(code, project.Key);

        var bug = await LoadTrackedBugAsync(project, number)
            ?? throw new NotFoundException(BugNotFoundMessage);

        return (project, bug, membership);
    }

    private Task<Bug?> LoadTrackedBugAsync(Project project, int number)
    {
        return _db.Bugs
            .Include(b => b.Author).ThenInclude(a => a.User)
            .Include(b => b.Assignee).ThenInclude(a => a!.User)
            .Include(b => b.PlannedIn)
            .Include(b => b.FixedIn)
            .Include(b => b.CodeChanges)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.ProjectId == project.Id && b.Number == number);
    }

    private async Task<(Project Project, ProjectMembership Viewer)> LoadProjectWithBugsAsync(Guid userId, string key)
    {
        var normalizedKey = Project.NormalizeKey(key);

        var project = await _db.Projects
            .AsNoTrackingWithIdentityResolution()
            .Include(p => p.Memberships.Where(m => m.UserId == userId && m.IsActive))
            .Include(p => p.Bugs)
            .ThenInclude(b => b.Assignee)
            .ThenInclude(a => a!.User)
            .Include(p => p.Bugs)
            .ThenInclude(b => b.FixedIn)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Key == normalizedKey)
            ?? throw new NotFoundException("Проект не найден.");

        var viewer = project.Memberships.FirstOrDefault(m => m.UserId == userId && m.IsActive)
            ?? throw new ForbiddenException("Нет доступа к проекту.");

        return (project, viewer);
    }

    private static Release? FindRelease(Project project, string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return null;

        var trimmed = version.Trim();
        return project.Releases.FirstOrDefault(r => r.Version == trimmed)
            ?? throw new DomainException($"Релиз {trimmed} не найден в проекте.");
    }

    private static Release RequireRelease(Project project, string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            throw new DomainException("Укажите релиз.");

        return FindRelease(project, version)!;
    }

    private static Developer FindDeveloper(Project project, Guid userId)
    {
        return project.Memberships.OfType<Developer>().FirstOrDefault(m => m.UserId == userId)
            ?? throw new DomainException("Ответственным можно назначить только действующего разработчика этого проекта.");
    }

    private static int ParseBugNumber(string code, string projectKey)
    {
        var trimmed = code.Trim();

        if (!trimmed.StartsWith(projectKey, StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(trimmed[projectKey.Length..], out var number))
            throw new NotFoundException(BugNotFoundMessage);

        return number;
    }

    private async Task<(Project Project, Teamlead Teamlead)> LoadForTeamleadAsync(
        Guid userId, string key, bool withReleases = false)
    {
        var normalizedKey = Project.NormalizeKey(key);

        IQueryable<Project> query = _db.Projects.Include(p => p.Memberships);
        if (withReleases)
            query = query.Include(p => p.Releases);

        var project = await query
            .FirstOrDefaultAsync(p => p.Key == normalizedKey)
            ?? throw new NotFoundException("Проект не найден.");

        var membership = project.Memberships.FirstOrDefault(m => m.UserId == userId && m.IsActive)
            ?? throw new ForbiddenException("Нет доступа к проекту.");

        if (membership is not Teamlead teamlead)
            throw new ForbiddenException("Это действие доступно только тимлиду проекта.");

        return (project, teamlead);
    }

    private async Task SaveDeactivationsFirstAsync()
    {
        var activated = _db.ChangeTracker.Entries<ProjectMembership>()
            .Where(e => e.Entity.IsActive && (e.State == EntityState.Added || e.State == EntityState.Modified))
            .Select(e => (Entry: e, State: e.State))
            .ToList();

        await using var transaction = await _db.Database.BeginTransactionAsync();

        foreach (var (entry, _) in activated)
            entry.State = EntityState.Unchanged;
        await _db.SaveChangesAsync();

        foreach (var (entry, state) in activated)
            entry.State = state;
        await SaveUniqueAsync(MemberExistsMessage);

        await transaction.CommitAsync();
    }

    private async Task SaveUniqueAsync(string uniqueViolationMessage)
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DomainException(uniqueViolationMessage);
        }
    }
}
