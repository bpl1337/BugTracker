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
}
