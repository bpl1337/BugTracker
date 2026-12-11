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

    // Получает контекст базы данных и хранилище файлов через внедрение зависимостей.
    public BugTrackerService(AppDbContext db, AttachmentStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    // Регистрирует нового пользователя: проверяет, что почта свободна, и сохраняет его; вызывается из AccountController при регистрации.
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

    // Проверяет почту и пароль при входе и возвращает пользователя; при любой ошибке даёт одно общее сообщение, чтобы не раскрывать, какая часть неверна.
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

    // Находит пользователя по Id без отслеживания; AccountController использует это, чтобы получить данные текущего пользователя.
    public Task<User?> FindUserAsync(Guid userId)
    {
        return _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
    }

    // Проверяет, занят ли ключ проекта (после нормализации); нужен для проверки ключа при создании проекта, так как ключ должен быть уникальным.
    public Task<bool> IsKeyTakenAsync(string? key)
    {
        var normalizedKey = Project.NormalizeKey(key);
        return _db.Projects.AnyAsync(p => p.Key == normalizedKey);
    }

    // Возвращает проекты, где пользователь является действующим участником, по названию; для списка проектов в ProjectsController.
    public Task<List<Project>> GetProjectsAsync(Guid userId)
    {
        return _db.Projects
            .AsNoTracking()
            .Where(p => p.Memberships.Any(m => m.UserId == userId && m.IsActive))
            .Include(p => p.Memberships.Where(m => m.UserId == userId && m.IsActive))
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    // Возвращает проект по ключу вместе с ролью текущего пользователя; 404, если проекта нет, и 403, если пользователь не его участник.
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

    // Создаёт проект, где автор становится тимлидом; ключ должен быть свободен; вызывается из ProjectsController при создании проекта.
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

    // Возвращает действующих участников проекта (сначала тимлид, потом по имени) для MembersController; доступно только участникам проекта.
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

    // Добавляет в проект разработчика или тестировщика по почте; делать это может только тимлид, повторное добавление участника запрещено.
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

    // Меняет роль участника на разработчика или тестировщика; только для тимлида, старая роль деактивируется до сохранения новой.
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

    // Исключает участника из проекта (деактивирует его членство); только для тимлида, вызывается из MembersController.
    public async Task RemoveMemberAsync(Guid userId, string key, Guid memberUserId)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key);

        var membership = project.Memberships.FirstOrDefault(m => m.UserId == memberUserId && m.IsActive)
            ?? throw new NotFoundException("Пользователь не является участником проекта.");

        membership.Deactivate(teamlead);
        await _db.SaveChangesAsync();
    }

    // Возвращает релизы проекта по сроку и номеру версии для ReleasesController; доступно только участникам проекта.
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

    // Добавляет в проект новый релиз с версией и необязательным сроком; только для тимлида, версия в проекте должна быть уникальной.
    public async Task<Release> AddReleaseAsync(Guid userId, string key, string? version, DateOnly? dueDate)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key, withReleases: true);

        var release = project.AddRelease(teamlead, version, dueDate);

        await SaveUniqueAsync($"Релиз {release.Version} уже есть в проекте.");
        return release;
    }

    // Помечает релиз выпущенным по номеру версии; только для тимлида, если релиза нет, будет 404.
    public async Task MarkReleasedAsync(Guid userId, string key, string version)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key, withReleases: true);

        var trimmed = version.Trim();
        var release = project.Releases.FirstOrDefault(r => r.Version == trimmed)
            ?? throw new NotFoundException("Релиз не найден.");

        release.MarkReleased(teamlead);
        await _db.SaveChangesAsync();
    }

    // Возвращает текущую дату из AppClock; контроллеры используют её, например для проверки сроков, не обращаясь к системным часам напрямую.
    public DateOnly GetToday() => AppClock.Today;

    // Возвращает список багов проекта для текущего участника с учётом фильтра и поискового запроса; используется в BugsController.
    public async Task<List<Bug>> GetBugsAsync(Guid userId, string key, BugFilter filter, string? query)
    {
        var (project, viewer) = await LoadProjectWithBugsAsync(userId, key);
        return project.GetBugs(viewer, filter, query);
    }

    // Ищет в проекте баги с похожим названием, чтобы при заведении нового бага предупредить о возможном дубле.
    public async Task<List<Bug>> FindSimilarBugsAsync(Guid userId, string key, string title)
    {
        var (project, _) = await LoadProjectWithBugsAsync(userId, key);
        return project.FindSimilar(title);
    }

    // Загружает баг по коду (ключ проекта и номер, например B12) со всей историей, комментариями и вложениями и ролью просматривающего; для карточки бага.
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

    // Создаёт баг от имени тестировщика проекта (другим ролям запрещено) и сохраняет его; при конфликте номера повторяет попытку до трёх раз.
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

    // Добавляет комментарий к багу от имени участника проекта и сохраняет его; вызывается из BugsController.
    public async Task<Comment> AddCommentAsync(Guid userId, string key, string code, string? text)
    {
        var (_, bug, author) = await LoadBugForChangeAsync(userId, key, code);

        var comment = bug.AddComment(author, text);
        await _db.SaveChangesAsync();
        return comment;
    }

    // Прикрепляет файл к багу: только автор-тестировщик; сначала пишет файл на диск, а при ошибке сохранения в базе удаляет его.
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

    // Находит вложение конкретного бага проекта и открывает его файл для скачивания; доступно только участникам проекта.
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

    // Планирует баг: приоритет, основание, релиз, срок и необязательный ответственный-разработчик; это право только тимлида.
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

    // Отклоняет баг с причиной, при дубле указывает исходный баг по коду; делать это может только тимлид проекта.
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

    // Назначает ответственным за баг разработчика проекта; доступно только тимлиду.
    public async Task AssignBugAsync(Guid userId, string key, string code, Guid developerUserId)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Teamlead teamlead)
            throw new ForbiddenException("Назначать ответственного может только тимлид проекта.");

        bug.AssignResponsible(teamlead, FindDeveloper(project, developerUserId));
        await _db.SaveChangesAsync();
    }

    // Берёт баг в работу от имени разработчика проекта; другим ролям нельзя.
    public async Task TakeBugAsync(Guid userId, string key, string code)
    {
        var (_, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Developer developer)
            throw new ForbiddenException("Взять баг в работу может только разработчик проекта.");

        bug.TakeInWork(developer);
        await _db.SaveChangesAsync();
    }

    // Передаёт исправление бага на проверку: релиз и ссылки на изменения кода (уже известные ссылки используются повторно); только разработчик.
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

    // Проверяет исправление бага с результатом и релизом, в котором проверяли; только тестировщик, правила смены статуса задаёт сущность Bug.
    public async Task VerifyFixAsync(Guid userId, string key, string code,
        VerificationResult result, string? release, string? reason)
    {
        var (project, bug, membership) = await LoadBugForChangeAsync(userId, key, code);

        if (membership is not Tester tester)
            throw new ForbiddenException("Проверять исправление может только тестировщик проекта.");

        bug.Verify(tester, result, FindRelease(project, release), reason);
        await _db.SaveChangesAsync();
    }

    // Возвращает уведомления пользователя, сначала непрочитанные; если нужны и прочитанные, добавляет их так, чтобы всего было не больше 100.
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

    // Считает непрочитанные уведомления пользователя для счётчика в интерфейсе.
    public Task<int> CountUnreadNotificationsAsync(Guid userId)
    {
        return VisibleNotifications(userId).CountAsync(n => !n.IsRead);
    }

    // Помечает одно уведомление пользователя прочитанным; чужое или недоступное уведомление даёт 404.
    public async Task MarkNotificationReadAsync(Guid userId, Guid notificationId)
    {
        var notification = await VisibleNotifications(userId, tracking: true)
            .FirstOrDefaultAsync(n => n.Id == notificationId)
            ?? throw new NotFoundException("Уведомление не найдено.");

        notification.MarkRead();
        await _db.SaveChangesAsync();
    }

    // Помечает прочитанными все непрочитанные уведомления пользователя.
    public async Task MarkAllNotificationsReadAsync(Guid userId)
    {
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var notification in unread)
            notification.MarkRead();

        await _db.SaveChangesAsync();
    }

    // Строит запрос уведомлений пользователя только по тем проектам, где он ещё действующий участник; tracking включает отслеживание для изменения.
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

    // Загружает проект, участие пользователя и отслеживаемый баг для изменения; общая проверка доступа и существования для всех действий над багом.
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

    // Загружает баг проекта по номеру с автором, исполнителем, релизами и изменениями кода в режиме отслеживания, чтобы его можно было изменить.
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

    // Загружает проект со всеми багами для чтения (список, поиск похожих) и проверяет, что пользователь является его участником.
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

    // Ищет релиз проекта по номеру версии; пустая версия даёт null, а несуществующая вызывает ошибку.
    private static Release? FindRelease(Project project, string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return null;

        var trimmed = version.Trim();
        return project.Releases.FirstOrDefault(r => r.Version == trimmed)
            ?? throw new DomainException($"Релиз {trimmed} не найден в проекте.");
    }

    // Возвращает релиз проекта по версии, когда релиз обязателен; если версия не указана, выбрасывает ошибку «Укажите релиз».
    private static Release RequireRelease(Project project, string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            throw new DomainException("Укажите релиз.");

        return FindRelease(project, version)!;
    }

    // Находит в проекте действующего разработчика по Id пользователя; нужен, чтобы ответственным назначали только разработчика этого проекта.
    private static Developer FindDeveloper(Project project, Guid userId)
    {
        return project.Memberships.OfType<Developer>().FirstOrDefault(m => m.UserId == userId)
            ?? throw new DomainException("Ответственным можно назначить только действующего разработчика этого проекта.");
    }

    // Разбирает код бага вида B12 (ключ проекта и номер) в номер, проверяя префикс ключа проекта; при неверном коде отвечает как «Баг не найден».
    private static int ParseBugNumber(string code, string projectKey)
    {
        var trimmed = code.Trim();

        if (!trimmed.StartsWith(projectKey, StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(trimmed[projectKey.Length..], out var number))
            throw new NotFoundException(BugNotFoundMessage);

        return number;
    }

    // Загружает проект и проверяет, что пользователь его тимлид; общий шаг для действий с участниками и релизами, доступных только тимлиду.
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

    // Сохраняет изменения в два шага: сначала деактивацию старой роли, затем активацию новой, в одной транзакции, чтобы не нарушить уникальность членства.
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

    // Сохраняет изменения и превращает нарушение уникальности в PostgreSQL в DomainException с понятным сообщением (почта, ключ, участник, релиз заняты).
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
