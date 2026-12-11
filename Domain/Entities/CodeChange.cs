using System.Text.RegularExpressions;
using BugTracker.Domain.Enums;
using BugTracker.Domain.Exceptions;
using BugTracker.Domain.Validation;

namespace BugTracker.Domain.Entities;

public class CodeChange
{
    public Guid Id { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public CodeChangeKind Kind { get; private set; }

    // Создаёт ссылку на коммит или merge request; проверяет, что это корректный HTTP/HTTPS-адрес, нужен при передаче бага на проверку.
    public CodeChange(CodeChangeKind kind, string? url)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));

        var trimmedUrl = TextRules.Required(url, 1000, "Укажите ссылку на изменение кода.", "Ссылка на изменение кода");
        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException("Укажите корректную HTTP/HTTPS-ссылку.");
        }

        Kind = kind;
        Url = trimmedUrl;
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private CodeChange() { }

    // Строит изменение кода из ввода разработчика: «!123» разворачивает в ссылку на MR/PR репозитория проекта, иначе тип определяется по ссылке.
    public static CodeChange FromInput(string? input, string? repositoryUrl)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new DomainException("Укажите ссылку на изменение кода.");

        var trimmed = input.Trim();
        var match = Regex.Match(trimmed, @"^!(\d+)$");
        if (match.Success)
        {
            if (string.IsNullOrWhiteSpace(repositoryUrl))
                throw new DomainException("У проекта не указан адрес репозитория. Укажите ссылку целиком.");

            var baseUrl = repositoryUrl.Trim().TrimEnd('/');
            var number = match.Groups[1].Value;
            var isGitHub = baseUrl.Contains("github.com", StringComparison.OrdinalIgnoreCase);
            var mergeRequestUrl = isGitHub
                ? $"{baseUrl}/pull/{number}"
                : $"{baseUrl}/-/merge_requests/{number}";
            return new CodeChange(CodeChangeKind.MergeRequest, mergeRequestUrl);
        }

        var kind = trimmed.Contains("/merge_requests/", StringComparison.OrdinalIgnoreCase) ||
                   trimmed.Contains("/pull/", StringComparison.OrdinalIgnoreCase)
            ? CodeChangeKind.MergeRequest
            : CodeChangeKind.Commit;
        return new CodeChange(kind, trimmed);
    }
}
