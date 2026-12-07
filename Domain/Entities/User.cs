using Microsoft.AspNetCore.Identity;
using BugTracker.Domain.Exceptions;

namespace BugTracker.Domain.Entities;
public class User
{
    public const int MinPasswordLength = 6;

    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Surname { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public List<ProjectMembership> Memberships { get; private set; } = new();
    public List<Notification> Notifications { get; private set; } = new();

    public User(string email, string name, string surname, string password)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Укажите имя.");

        if (string.IsNullOrWhiteSpace(surname))
            throw new DomainException("Укажите фамилию.");

        Email = NormalizeEmail(email);
        Name = name.Trim();
        Surname = surname.Trim();
        SetPassword(password);
    }

    private User() { }

    public void SetPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new DomainException("Введите пароль.");

        if (password.Length < MinPasswordLength)
            throw new DomainException($"Пароль должен быть не короче {MinPasswordLength} символов.");

        PasswordHash = new PasswordHasher<User>().HashPassword(this, password);
    }

    public static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Укажите почту.");

        return email.Trim().ToLowerInvariant();
    }

    public bool CheckPassword(string password)
    {
        var result = new PasswordHasher<User>().VerifyHashedPassword(this, PasswordHash, password);
        return result != PasswordVerificationResult.Failed;
    }
    
    public List<Notification> GetUnreadNotifications()
    {
        return Notifications.Where(n => !n.IsRead).ToList();
    }
}
