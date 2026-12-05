using System.Text.RegularExpressions;
using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;

public class CodeChange
{
    public Guid Id { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public CodeChangeKind Kind { get; private set; }

    public CodeChange(CodeChangeKind kind, string url)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));

        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("Укажите ссылку на изменение кода.", nameof(url));

        var trimmedUrl = url.Trim();
        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Укажите корректную HTTP/HTTPS-ссылку.", nameof(url));
        }

        Kind = kind;
        Url = trimmedUrl;
    }

    private CodeChange() { }

    public static CodeChange FromInput(string input, string? repositoryUrl)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ArgumentException("Укажите ссылку на изменение кода.", nameof(input));

        var trimmed = input.Trim();
        var match = Regex.Match(trimmed, @"^!(\d+)$");
        if (match.Success)
        {
            if (string.IsNullOrWhiteSpace(repositoryUrl))
                throw new ArgumentException("У проекта не указан адрес репозитория. Укажите ссылку целиком.", nameof(repositoryUrl));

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
