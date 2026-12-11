using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using BugTracker.Domain.Exceptions;
using BugTracker.Domain.Validation;

namespace BugTracker.Domain.Entities;
public class User
{
    public const int MinPasswordLength = 6;
    public const int MaxPasswordLength = 100;
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 256;

    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[a-z]{2,}$");
    private static readonly Regex PersonNamePattern = new(@"^\p{L}+(?:[ '’\-]\p{L}+)*$");

    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Surname { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public List<ProjectMembership> Memberships { get; private set; } = new();
    public List<Notification> Notifications { get; private set; } = new();

    // Создаёт пользователя при регистрации: нормализует почту, имя и фамилию и сохраняет хеш пароля.
    public User(string? email, string? name, string? surname, string? password)
    {
        var normalizedName = NormalizePersonName(name, "Укажите имя.", "Имя",
            "Имя может содержать только буквы, дефис и пробел.");
        var normalizedSurname = NormalizePersonName(surname, "Укажите фамилию.", "Фамилия",
            "Фамилия может содержать только буквы, дефис и пробел.");

        Email = NormalizeEmail(email);
        Name = normalizedName;
        Surname = normalizedSurname;
        SetPassword(password);
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private User() { }

    // Проверяет правила пароля (длина, латиница, цифра, без пробелов) и сохраняет его хеш; вызывается из конструктора при регистрации.
    public void SetPassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new DomainException("Введите пароль.");

        if (password.Length < MinPasswordLength)
            throw new DomainException($"Пароль должен быть не короче {MinPasswordLength} символов.");

        if (password.Length > MaxPasswordLength)
            throw new DomainException($"Пароль должен быть не длиннее {MaxPasswordLength} символов.");

        if (password.Any(c => c < 33 || c > 126))
            throw new DomainException("Пароль может содержать только латинские буквы, цифры и символы без пробелов.");

        if (!password.Any(char.IsAsciiLetter) || !password.Any(char.IsAsciiDigit))
            throw new DomainException("Пароль должен содержать хотя бы одну латинскую букву и одну цифру.");

        PasswordHash = new PasswordHasher<User>().HashPassword(this, password);
    }

    // Приводит почту к нижнему регистру и проверяет формат; нужен при регистрации и входе, чтобы почта сравнивалась единообразно.
    public static string NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Укажите почту.");

        var normalized = email.Trim().ToLowerInvariant();
        if (!IsValidFormat(normalized))
            throw new DomainException("Укажите почту в формате name@example.com.");

        return normalized;
    }

    // Проверяет формат почты по шаблону и ограничению длины; вспомогательный метод для NormalizeEmail.
    private static bool IsValidFormat(string normalizedEmail)
    {
        return normalizedEmail.Length <= MaxEmailLength && EmailPattern.IsMatch(normalizedEmail);
    }

    // Проверяет имя или фамилию (только буквы, дефис, пробел) и делает каждую часть с заглавной буквы («анна-мария» → «Анна-Мария»).
    private static string NormalizePersonName(string? value, string emptyMessage, string fieldName, string invalidMessage)
    {
        var trimmed = TextRules.Required(value, MaxNameLength, emptyMessage, fieldName);

        if (!PersonNamePattern.IsMatch(trimmed))
            throw new DomainException(invalidMessage);

        var chars = new char[trimmed.Length];
        var startOfPart = true;
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (c == ' ' || c == '-')
            {
                chars[i] = c;
                startOfPart = true;
            }
            else
            {
                chars[i] = startOfPart ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);
                startOfPart = false;
            }
        }

        return new string(chars);
    }

    // Проверяет пароль по сохранённому хешу; нужен при входе в систему.
    public bool CheckPassword(string password)
    {
        var result = new PasswordHasher<User>().VerifyHashedPassword(this, PasswordHash, password);
        return result != PasswordVerificationResult.Failed;
    }
    
    // Возвращает непрочитанные уведомления из уже загруженных; метод домена по МПП, API считает их запросом в сервисе.
    public List<Notification> GetUnreadNotifications()
    {
        return Notifications.Where(n => !n.IsRead).ToList();
    }
}
