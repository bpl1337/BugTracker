using BugTracker.Data;
using BugTracker.Domain.Entities;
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

    private readonly AppDbContext _db;

    public BugTrackerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<User> RegisterUserAsync(string name, string surname, string email, string password)
    {
        var normalizedEmail = User.NormalizeEmail(email);

        if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail))
            throw new DomainException(EmailTakenMessage);

        var user = new User(email, name, surname, password);
        _db.Users.Add(user);

        await SaveUniqueAsync(EmailTakenMessage);
        return user;
    }

    // Если будет не лень - сделать фиктивную проверку хеша.
    public async Task<User> AuthenticateAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new DomainException(InvalidCredentialsMessage);

        var normalizedEmail = User.NormalizeEmail(email);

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

    public Task<bool> IsKeyTakenAsync(string key)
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
        Guid creatorId, string name, string key, string? repositoryUrl, string? description)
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

    public async Task<ProjectMembership> AddMemberAsync(Guid userId, string key, string email, string role)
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

    public async Task ChangeMemberRoleAsync(Guid userId, string key, Guid memberUserId, string role)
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
            .ThenBy(r => r.Version)
            .ToList();
    }

    public async Task<Release> AddReleaseAsync(Guid userId, string key, string version, DateOnly? dueDate)
    {
        var (project, teamlead) = await LoadForTeamleadAsync(userId, key, withReleases: true);

        var release = project.AddRelease(teamlead, version, dueDate);

        await SaveUniqueAsync($"Релиз {release.Version} уже есть в проекте.");
        return release;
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
