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
